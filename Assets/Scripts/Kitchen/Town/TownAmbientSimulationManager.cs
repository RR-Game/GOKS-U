using System;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Singleton persisten (DontDestroyOnLoad) yang mensimulasikan traffic kendaraan (maks 8)
	/// dan NPC pejalan kaki (maks 10) secara matematis lintas scene tanpa 3D object/draw call
	/// saat player berada di luar TownStreetScene.
	/// </summary>
	public class TownAmbientSimulationManager : MonoBehaviour
	{
		public const int MaxVehicles = 8;
		public const int MaxPedestrians = 10;
		private const float OffscreenTickInterval = 0.25f;

		public static TownAmbientSimulationManager Instance { get; private set; }

		[Header("Densitas & Parameter Lalu Lintas")]
		[SerializeField] private float carSafeFollowDistance = 5.2f;
		[SerializeField] private float motoSafeFollowDistance = 3.4f;
		[SerializeField] private float playerYieldDistance = 4.2f;
		[SerializeField] private float pedestrianAvoidPlayerDist = 1.45f;

		[Header("Data Rute Waypoint (Diisi Otomatis oleh TownAmbientSetupEditor)")]
		[SerializeField] private AmbientWaypointRoute[] vehicleRoutes = Array.Empty<AmbientWaypointRoute>();
		[SerializeField] private AmbientWaypointRoute[] pedestrianRoutes = Array.Empty<AmbientWaypointRoute>();

		private readonly VehicleSimState[] _vehicles = new VehicleSimState[MaxVehicles];
		private readonly PedestrianSimState[] _pedestrians = new PedestrianSimState[MaxPedestrians];

		private int _vehiclePrefabCount = 14;
		private int _motoStartIndex = 6;
		private int _skinCount = 10;

		private bool _routesConfigured;
		private bool _agentsInitialized;
		private bool _isTownSceneActive;
		private Transform _playerTransform;
		private GameDayManager _cachedDayManager;
		private float _offscreenAccum;
		private float _densityRefreshTimer;
		private int _targetActiveVehicles = 6;
		private int _targetActivePedestrians = 7;

		public VehicleSimState[] Vehicles => _vehicles;
		public PedestrianSimState[] Pedestrians => _pedestrians;
		public AmbientWaypointRoute[] VehicleRoutes => vehicleRoutes;
		public AmbientWaypointRoute[] PedestrianRoutes => pedestrianRoutes;

		public static TownAmbientSimulationManager GetOrCreate()
		{
			if (Instance != null)
			{
				return Instance;
			}

			TownAmbientSimulationManager existing = FindAnyObjectByType<TownAmbientSimulationManager>();
			if (existing != null)
			{
				Instance = existing;
				return existing;
			}

			GameObject go = new GameObject("TownAmbientSimulationManager");
			TownAmbientSimulationManager created = go.AddComponent<TownAmbientSimulationManager>();
			return created;
		}

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}

			Instance = this;
			DontDestroyOnLoad(gameObject);
		}

		private void OnDestroy()
		{
			if (Instance == this)
			{
				Instance = null;
			}
		}

		public void ConfigureCatalogAndRoutes(
			AmbientWaypointRoute[] vehRoutes,
			AmbientWaypointRoute[] pedRoutes,
			int totalVehiclePrefabs,
			int motorcycleStartIdx,
			int totalSkins)
		{
			if (!_routesConfigured && vehRoutes != null && vehRoutes.Length > 0)
			{
				vehicleRoutes = vehRoutes;
			}
			if (!_routesConfigured && pedRoutes != null && pedRoutes.Length > 0)
			{
				pedestrianRoutes = pedRoutes;
			}

			_vehiclePrefabCount = Mathf.Max(1, totalVehiclePrefabs);
			_motoStartIndex = Mathf.Clamp(motorcycleStartIdx, 0, _vehiclePrefabCount);
			_skinCount = Mathf.Max(1, totalSkins);
			_routesConfigured = true;

			if (!_agentsInitialized)
			{
				InitializeAgents();
			}
		}

		public void SetTownSceneActive(bool active, Transform playerTransform)
		{
			_isTownSceneActive = active;
			_playerTransform = playerTransform;
			_cachedDayManager = FindAnyObjectByType<GameDayManager>();

			if (active && _offscreenAccum > 0.01f)
			{
				StepAll(_offscreenAccum, checkPlayer: false);
				_offscreenAccum = 0f;
			}
		}

		public void SetPlayerTransform(Transform playerTransform)
		{
			_playerTransform = playerTransform;
		}

		private void Update()
		{
			if (!_agentsInitialized)
			{
				return;
			}

			float dt = Time.deltaTime;
			if (dt <= 0f) return;

			_densityRefreshTimer -= dt;
			if (_densityRefreshTimer <= 0f)
			{
				_densityRefreshTimer = 2f;
				UpdateTimeOfDayDensity();
			}

			if (_isTownSceneActive)
			{
				StepAll(dt, checkPlayer: true);
			}
			else
			{
				// Simulasi matematis ringan saat player di luar Kota (0.25s step)
				_offscreenAccum += dt;
				if (_offscreenAccum >= OffscreenTickInterval)
				{
					float step = Mathf.Min(_offscreenAccum, 1.0f);
					_offscreenAccum -= step;
					StepAll(step, checkPlayer: false);
				}
			}
		}

		private void InitializeAgents()
		{
			_agentsInitialized = true;
			UpdateTimeOfDayDensity();

			int lastSkin = -1;
			for (int i = 0; i < MaxVehicles; i++)
			{
				bool isMoto = i >= 3; // 3 mobil, 5 motor campuran seimbang di jalan Indo
				if (_motoStartIndex >= _vehiclePrefabCount) isMoto = false;
				else if (_motoStartIndex == 0) isMoto = true;

				int prefabIdx = isMoto
					? UnityEngine.Random.Range(_motoStartIndex, _vehiclePrefabCount)
					: UnityEngine.Random.Range(0, Mathf.Max(1, _motoStartIndex));

				int routeIdx = PickVehicleRouteIndex(isMoto, i);
				float baseSpeed = isMoto
					? UnityEngine.Random.Range(4.5f, 6.0f)
					: UnityEngine.Random.Range(3.8f, 5.0f);

				AmbientWaypointRoute route = (vehicleRoutes != null && routeIdx >= 0 && routeIdx < vehicleRoutes.Length)
					? vehicleRoutes[routeIdx]
					: null;

				int segCount = (route != null && route.waypoints != null) ? route.waypoints.Length : 0;
				int segIdx = segCount > 1 ? (i * 2) % segCount : 0;
				float segProg = ((i * 0.37f) % 1f);

				EvaluateRoutePose(route, segIdx, segProg, out Vector3 pos, out Vector3 fwd, out _, out _);

				_vehicles[i] = new VehicleSimState
				{
					isActive = i < _targetActiveVehicles && segCount >= 2,
					isMotorcycle = isMoto,
					prefabIndex = prefabIdx,
					routeIndex = routeIdx,
					segmentIndex = segIdx,
					segmentProgress = segProg,
					worldPos = pos,
					forwardDir = fwd,
					currentSpeed = baseSpeed,
					baseSpeed = baseSpeed,
					steerInput = 0f,
					waitTimer = 0f,
					isStopped = false
				};
			}

			for (int i = 0; i < MaxPedestrians; i++)
			{
				int skinIdx = PickNonConsecutiveSkin(lastSkin);
				lastSkin = skinIdx;

				int routeIdx = (pedestrianRoutes != null && pedestrianRoutes.Length > 0)
					? i % pedestrianRoutes.Length
					: -1;
				AmbientWaypointRoute route = (pedestrianRoutes != null && routeIdx >= 0 && routeIdx < pedestrianRoutes.Length)
					? pedestrianRoutes[routeIdx]
					: null;

				int segCount = (route != null && route.waypoints != null) ? route.waypoints.Length : 0;
				int segIdx = segCount > 1 ? (i * 3) % segCount : 0;
				float segProg = ((i * 0.29f) % 1f);
				float baseSpeed = UnityEngine.Random.Range(1.15f, 1.65f);

				EvaluateRoutePose(route, segIdx, segProg, out Vector3 pos, out Vector3 fwd, out _, out _);

				_pedestrians[i] = new PedestrianSimState
				{
					isActive = i < _targetActivePedestrians && segCount >= 2,
					skinIndex = skinIdx,
					routeIndex = routeIdx,
					segmentIndex = segIdx,
					segmentProgress = segProg,
					worldPos = pos,
					forwardDir = fwd,
					currentSpeed = baseSpeed,
					baseSpeed = baseSpeed,
					waitTimer = 0f,
					isStopped = false,
					lateralAvoidOffset = Vector3.zero
				};
			}
		}

		private void UpdateTimeOfDayDensity()
		{
			float minutes = 600f; // Fallback 10:00
			if (GameSessionManager.Instance != null && GameSessionManager.Instance.HasActiveSession)
			{
				minutes = GameSessionManager.Instance.CurrentData.currentTimeMinutes;
			}
			else if (_cachedDayManager != null)
			{
				minutes = _cachedDayManager.CurrentTimeMinutes;
			}

			int hour = Mathf.FloorToInt(minutes / 60f) % 24;
			if (hour < 0) hour += 24;

			if ((hour >= 6 && hour < 10) || (hour >= 16 && hour < 20))
			{
				// Jam sibuk pagi & sore: 6-8 kendaraan, 8-10 pejalan kaki
				_targetActiveVehicles = 8;
				_targetActivePedestrians = 10;
			}
			else if (hour >= 10 && hour < 16)
			{
				// Siang normal: 4-6 kendaraan, 6-8 pejalan kaki
				_targetActiveVehicles = 5;
				_targetActivePedestrians = 7;
			}
			else
			{
				// Malam sepi (20:00-06:00): 2-3 kendaraan, 2-4 pejalan kaki
				_targetActiveVehicles = 3;
				_targetActivePedestrians = 3;
			}

			if (GameSessionManager.IsLowEndDevice)
			{
				_targetActiveVehicles = Mathf.Max(1, Mathf.RoundToInt(_targetActiveVehicles * 0.5f));
				_targetActivePedestrians = Mathf.Max(1, Mathf.RoundToInt(_targetActivePedestrians * 0.5f));
			}

			for (int i = 0; i < MaxVehicles; i++)
			{
				bool hasRoute = vehicleRoutes != null && _vehicles[i].routeIndex >= 0 && _vehicles[i].routeIndex < vehicleRoutes.Length;
				_vehicles[i].isActive = hasRoute && i < _targetActiveVehicles;
			}

			for (int i = 0; i < MaxPedestrians; i++)
			{
				bool hasRoute = pedestrianRoutes != null && _pedestrians[i].routeIndex >= 0 && _pedestrians[i].routeIndex < pedestrianRoutes.Length;
				_pedestrians[i].isActive = hasRoute && i < _targetActivePedestrians;
			}
		}

		private void StepAll(float dt, bool checkPlayer)
		{
			bool hasPlayer = checkPlayer && _playerTransform != null;
			Vector3 playerPos = hasPlayer ? _playerTransform.position : Vector3.zero;

			StepVehicles(dt, hasPlayer, playerPos);
			StepPedestrians(dt, hasPlayer, playerPos);
		}

		private void StepVehicles(float dt, bool hasPlayer, Vector3 playerPos)
		{
			if (vehicleRoutes == null || vehicleRoutes.Length == 0) return;

			for (int i = 0; i < MaxVehicles; i++)
			{
				VehicleSimState v = _vehicles[i];
				if (!v.isActive || v.routeIndex < 0 || v.routeIndex >= vehicleRoutes.Length)
				{
					continue;
				}

				AmbientWaypointRoute route = vehicleRoutes[v.routeIndex];
				if (route == null || route.waypoints == null || route.waypoints.Length < 2)
				{
					continue;
				}

				float desiredSpeed = v.baseSpeed;
				EvaluateRoutePose(route, v.segmentIndex, v.segmentProgress, out Vector3 posePos, out Vector3 poseFwd, out float wpSpeedMult, out float turnSteer);
				desiredSpeed *= wpSpeedMult;

				bool mustStop = false;

				// 1. Cek jarak aman ke kendaraan lain di depan dalam arah yang sama
				float followDist = v.isMotorcycle ? motoSafeFollowDistance : carSafeFollowDistance;
				float followDistSq = followDist * followDist;
				for (int j = 0; j < MaxVehicles; j++)
				{
					if (j == i || !_vehicles[j].isActive) continue;

					Vector3 toOther = _vehicles[j].worldPos - v.worldPos;
					toOther.y = 0f;
					float distSq = toOther.sqrMagnitude;
					if (distSq > followDistSq || distSq < 0.001f) continue;

					float invDist = 1f / Mathf.Sqrt(distSq);
					Vector3 dirToOther = toOther * invDist;
					float aheadDot = Vector3.Dot(v.forwardDir, dirToOther);
					float sameDirDot = Vector3.Dot(v.forwardDir, _vehicles[j].forwardDir);

					if (aheadDot > 0.72f && sameDirDot > 0.25f)
					{
						float dist = Mathf.Sqrt(distSq);
						if (dist < followDist * 0.62f)
						{
							mustStop = true;
							break;
						}
						desiredSpeed = Mathf.Min(desiredSpeed, _vehicles[j].currentSpeed * 0.75f);
					}
				}

				// 2. Cek jika player menyeberang di depan kendaraan
				if (!mustStop && hasPlayer)
				{
					Vector3 toPlayer = playerPos - v.worldPos;
					toPlayer.y = 0f;
					float pDistSq = toPlayer.sqrMagnitude;
					if (pDistSq <= playerYieldDistance * playerYieldDistance && pDistSq > 0.001f)
					{
						float pDist = Mathf.Sqrt(pDistSq);
						float aheadDot = Vector3.Dot(v.forwardDir, toPlayer / pDist);
						if (aheadDot > 0.68f)
						{
							mustStop = true;
						}
					}
				}

				float targetSpeed = mustStop ? 0f : desiredSpeed;
				float accelRate = mustStop ? 10f : 4.5f;
				v.currentSpeed = Mathf.MoveTowards(v.currentSpeed, targetSpeed, accelRate * dt);
				v.isStopped = v.currentSpeed < 0.08f;
				v.steerInput = Mathf.MoveTowards(v.steerInput, turnSteer, 6f * dt);

				if (v.currentSpeed > 0.01f)
				{
					AdvanceAlongRoute(route, v.currentSpeed * dt, ref v.segmentIndex, ref v.segmentProgress, out _);
					EvaluateRoutePose(route, v.segmentIndex, v.segmentProgress, out posePos, out poseFwd, out _, out _);
				}

				v.worldPos = posePos;
				if (poseFwd.sqrMagnitude > 0.001f)
				{
					v.forwardDir = Vector3.Slerp(v.forwardDir.sqrMagnitude > 0.001f ? v.forwardDir : poseFwd, poseFwd, Mathf.Clamp01(10f * dt)).normalized;
				}
				_vehicles[i] = v;
			}
		}

		private void StepPedestrians(float dt, bool hasPlayer, Vector3 playerPos)
		{
			if (pedestrianRoutes == null || pedestrianRoutes.Length == 0) return;

			for (int i = 0; i < MaxPedestrians; i++)
			{
				PedestrianSimState p = _pedestrians[i];
				if (!p.isActive || p.routeIndex < 0 || p.routeIndex >= pedestrianRoutes.Length)
				{
					continue;
				}

				AmbientWaypointRoute route = pedestrianRoutes[p.routeIndex];
				if (route == null || route.waypoints == null || route.waypoints.Length < 2)
				{
					continue;
				}

				if (p.waitTimer > 0f)
				{
					p.waitTimer -= dt;
					p.currentSpeed = 0f;
					p.isStopped = true;
					_pedestrians[i] = p;
					continue;
				}

				// Hindari menembus player bila berpapasan dekat
				Vector3 targetAvoid = Vector3.zero;
				bool yieldingToPlayer = false;
				if (hasPlayer)
				{
					Vector3 toPlayer = playerPos - p.worldPos;
					toPlayer.y = 0f;
					float distSq = toPlayer.sqrMagnitude;
					if (distSq < pedestrianAvoidPlayerDist * pedestrianAvoidPlayerDist && distSq > 0.0001f)
					{
						float dist = Mathf.Sqrt(distSq);
						Vector3 side = new Vector3(-p.forwardDir.z, 0f, p.forwardDir.x);
						float sideSign = Vector3.Dot(toPlayer, side) >= 0f ? -1f : 1f;
						targetAvoid = side * (sideSign * 0.75f);
						if (dist < 0.85f) yieldingToPlayer = true;
					}
				}
				p.lateralAvoidOffset = Vector3.MoveTowards(p.lateralAvoidOffset, targetAvoid, 2.2f * dt);

				p.currentSpeed = yieldingToPlayer ? 0f : p.baseSpeed;
				p.isStopped = yieldingToPlayer;

				if (!yieldingToPlayer)
				{
					bool crossedWaypoint = AdvanceAlongRoute(route, p.currentSpeed * dt, ref p.segmentIndex, ref p.segmentProgress, out int arrivedWpIdx);
					if (crossedWaypoint && arrivedWpIdx >= 0 && arrivedWpIdx < route.waypoints.Length)
					{
						float idleProb = route.waypoints[arrivedWpIdx].idleChance;
						if (idleProb > 0f && UnityEngine.Random.value <= idleProb)
						{
							p.waitTimer = UnityEngine.Random.Range(2f, 4f);
							p.currentSpeed = 0f;
							p.isStopped = true;
						}
					}
				}

				EvaluateRoutePose(route, p.segmentIndex, p.segmentProgress, out Vector3 basePos, out Vector3 fwd, out _, out _);
				p.worldPos = basePos + p.lateralAvoidOffset;
				if (fwd.sqrMagnitude > 0.001f)
				{
					p.forwardDir = Vector3.Slerp(p.forwardDir.sqrMagnitude > 0.001f ? p.forwardDir : fwd, fwd, Mathf.Clamp01(8f * dt)).normalized;
				}
				_pedestrians[i] = p;
			}
		}

		private int PickVehicleRouteIndex(bool isMoto, int slotIndex)
		{
			if (vehicleRoutes == null || vehicleRoutes.Length == 0) return -1;

			// Cari rute yang valid untuk tipe kendaraan
			int matchCount = 0;
			for (int i = 0; i < vehicleRoutes.Length; i++)
			{
				AmbientWaypointRoute r = vehicleRoutes[i];
				if (r == null || r.waypoints == null || r.waypoints.Length < 2) continue;
				if (!isMoto && r.category == AmbientRouteCategory.MotorcycleOnly) continue;
				matchCount++;
			}

			if (matchCount == 0) return -1;

			// Jika motor, prioritaskan salah satu slot ke rute khusus motor bila tersedia
			if (isMoto)
			{
				for (int i = 0; i < vehicleRoutes.Length; i++)
				{
					if (vehicleRoutes[i] != null && vehicleRoutes[i].category == AmbientRouteCategory.MotorcycleOnly && (slotIndex % 3 == 0))
					{
						return i;
					}
				}
			}

			int pick = slotIndex % matchCount;
			int seen = 0;
			for (int i = 0; i < vehicleRoutes.Length; i++)
			{
				AmbientWaypointRoute r = vehicleRoutes[i];
				if (r == null || r.waypoints == null || r.waypoints.Length < 2) continue;
				if (!isMoto && r.category == AmbientRouteCategory.MotorcycleOnly) continue;
				if (seen == pick) return i;
				seen++;
			}
			return 0;
		}

		private int PickNonConsecutiveSkin(int avoid)
		{
			if (_skinCount <= 1) return 0;
			int chosen = UnityEngine.Random.Range(0, _skinCount);
			if (chosen == avoid)
			{
				chosen = (chosen + UnityEngine.Random.Range(1, _skinCount)) % _skinCount;
			}
			return chosen;
		}

		private static bool AdvanceAlongRoute(
			AmbientWaypointRoute route,
			float travelDist,
			ref int segmentIndex,
			ref float segmentProgress,
			out int arrivedWaypointIndex)
		{
			arrivedWaypointIndex = -1;
			bool crossed = false;
			int count = route.waypoints.Length;
			if (count < 2 || travelDist <= 0f) return false;

			float remaining = travelDist;
			int safety = 0;
			while (remaining > 0f && safety < 8)
			{
				safety++;
				int nextIdx = GetNextIndex(segmentIndex, count, route.closedLoop);
				Vector3 a = route.waypoints[segmentIndex].position;
				Vector3 b = route.waypoints[nextIdx].position;
				float segLen = Vector3.Distance(a, b);
				if (segLen < 0.05f)
				{
					segmentIndex = nextIdx;
					segmentProgress = 0f;
					continue;
				}

				float distLeftOnSeg = (1f - segmentProgress) * segLen;
				if (remaining < distLeftOnSeg)
				{
					segmentProgress += remaining / segLen;
					remaining = 0f;
				}
				else
				{
					remaining -= distLeftOnSeg;
					segmentIndex = nextIdx;
					segmentProgress = 0f;
					arrivedWaypointIndex = nextIdx;
					crossed = true;
				}
			}

			return crossed;
		}

		private static void EvaluateRoutePose(
			AmbientWaypointRoute route,
			int segmentIndex,
			float segmentProgress,
			out Vector3 pos,
			out Vector3 fwd,
			out float speedMult,
			out float turnSteer)
		{
			pos = Vector3.zero;
			fwd = Vector3.forward;
			speedMult = 1f;
			turnSteer = 0f;
			if (route == null || route.waypoints == null || route.waypoints.Length < 2) return;

			int count = route.waypoints.Length;
			int curIdx = Mathf.Clamp(segmentIndex, 0, count - 1);
			int nextIdx = GetNextIndex(curIdx, count, route.closedLoop);
			int afterIdx = GetNextIndex(nextIdx, count, route.closedLoop);

			Vector3 a = route.waypoints[curIdx].position;
			Vector3 b = route.waypoints[nextIdx].position;
			Vector3 c = route.waypoints[afterIdx].position;

			float t = Mathf.Clamp01(segmentProgress);
			pos = Vector3.Lerp(a, b, t);

			Vector3 dirAB = b - a;
			dirAB.y = 0f;
			if (dirAB.sqrMagnitude > 0.0001f) dirAB.Normalize();
			else dirAB = Vector3.forward;

			Vector3 dirBC = c - b;
			dirBC.y = 0f;
			if (dirBC.sqrMagnitude > 0.0001f) dirBC.Normalize();
			else dirBC = dirAB;

			// Haluskan arah hadap & sudut setir mendekati tikungan
			float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, 1.0f, t));
			fwd = Vector3.Slerp(dirAB, dirBC, blend).normalized;

			speedMult = Mathf.Lerp(route.waypoints[curIdx].speedMultiplier, route.waypoints[nextIdx].speedMultiplier, t);
			float signedAngle = Vector3.SignedAngle(dirAB, dirBC, Vector3.up);
			turnSteer = t > 0.55f ? Mathf.Clamp(signedAngle / 45f, -1f, 1f) : 0f;
		}

		private static int GetNextIndex(int current, int count, bool closedLoop)
		{
			if (closedLoop)
			{
				return (current + 1) % count;
			}
			return current + 1 < count ? current + 1 : 0;
		}
	}
}
