using UnityEngine;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Manages 3 lightweight URP-friendly ParticleSystems above a wok:
	/// orange/yellow flame + bursts (Raw), soft rising steam (Cooked), and dark smoke (near/at Burned).
	/// </summary>
	public class WokVfxController : MonoBehaviour
	{
		[SerializeField] private Vector3 localOffset = new Vector3(0f, 0.85f, 0f);

		private Transform _vfxRoot;
		private ParticleSystem _flamePs;
		private ParticleSystem _steamPs;
		private ParticleSystem _smokePs;

		private static Material _sharedParticleMat;
		private static Texture2D _sharedSoftCircleTex;

		private bool _initialized;

		public void SetAnchorLocalPosition(Vector3 offset)
		{
			localOffset = offset;
			if (_vfxRoot != null)
			{
				_vfxRoot.localPosition = localOffset;
			}
		}

		private void Awake()
		{
			EnsureInitialized();
		}

		private void OnDisable()
		{
			StopAll(clearImmediately: true);
		}

		public void StopAll(bool clearImmediately = false)
		{
			ParticleSystemStopBehavior behavior = clearImmediately
				? ParticleSystemStopBehavior.StopEmittingAndClear
				: ParticleSystemStopBehavior.StopEmitting;

			if (_flamePs != null && _flamePs.isPlaying) _flamePs.Stop(true, behavior);
			if (_steamPs != null && _steamPs.isPlaying) _steamPs.Stop(true, behavior);
			if (_smokePs != null && _smokePs.isPlaying) _smokePs.Stop(true, behavior);
		}

		public void PlayStartBurst()
		{
			EnsureInitialized();
			if (_flamePs != null)
			{
				_flamePs.Emit(10);
			}
		}

		public void PlayFlareBurst()
		{
			EnsureInitialized();
			if (_flamePs != null)
			{
				_flamePs.Emit(16);
			}
		}

		public void UpdateState(bool hasItem, KitchenItemState state, float burnProgress)
		{
			if (!hasItem)
			{
				StopAll(clearImmediately: false);
				return;
			}

			EnsureInitialized();

			bool wantFlame = state == KitchenItemState.Raw;
			bool wantSteam = state == KitchenItemState.Cooked;
			bool wantSmoke = state == KitchenItemState.Burned || (state == KitchenItemState.Cooked && burnProgress >= 0.7f);

			SetPlaying(_flamePs, wantFlame);
			SetPlaying(_steamPs, wantSteam);
			SetPlaying(_smokePs, wantSmoke);
		}

		private static void SetPlaying(ParticleSystem ps, bool shouldPlay)
		{
			if (ps == null) return;
			if (shouldPlay && !ps.isEmitting)
			{
				ps.Play();
			}
			else if (!shouldPlay && ps.isEmitting)
			{
				ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
			}
		}

		private void EnsureInitialized()
		{
			if (_initialized) return;
			_initialized = true;

			GameObject root = new GameObject("WokVfxRoot");
			root.transform.SetParent(transform, false);
			root.transform.localPosition = localOffset;
			_vfxRoot = root.transform;

			Material mat = GetOrCreateParticleMaterial();

			_flamePs = CreateFlameSystem(root.transform, mat);
			_steamPs = CreateSteamSystem(root.transform, mat);
			_smokePs = CreateSmokeSystem(root.transform, mat);
		}

		private static ParticleSystem CreateFlameSystem(Transform parent, Material mat)
		{
			ParticleSystem ps = CreateBaseSystem(parent, "FlameVfx", mat, 28);
			var main = ps.main;
			main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.38f);
			main.startSpeed = new ParticleSystem.MinMaxCurve(0.65f, 1.35f);
			main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
			main.startColor = new ParticleSystem.MinMaxGradient(
				new Color(1f, 0.42f, 0.08f, 0.92f),
				new Color(1f, 0.86f, 0.22f, 0.95f));
			main.gravityModifier = -0.35f;

			var emission = ps.emission;
			emission.rateOverTime = 24f;

			var shape = ps.shape;
			shape.shapeType = ParticleSystemShapeType.Cone;
			shape.angle = 22f;
			shape.radius = 0.16f;
			shape.rotation = new Vector3(-90f, 0f, 0f);

			var sizeOverLifetime = ps.sizeOverLifetime;
			sizeOverLifetime.enabled = true;
			sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.1f));

			return ps;
		}

		private static ParticleSystem CreateSteamSystem(Transform parent, Material mat)
		{
			ParticleSystem ps = CreateBaseSystem(parent, "SteamVfx", mat, 16);
			var main = ps.main;
			main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.25f);
			main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
			main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
			main.startColor = new Color(1f, 1f, 1f, 0.34f);

			var emission = ps.emission;
			emission.rateOverTime = 7f;

			var shape = ps.shape;
			shape.shapeType = ParticleSystemShapeType.Cone;
			shape.angle = 12f;
			shape.radius = 0.15f;
			shape.rotation = new Vector3(-90f, 0f, 0f);

			var colorOverLifetime = ps.colorOverLifetime;
			colorOverLifetime.enabled = true;
			var grad = new Gradient();
			grad.SetKeys(
				new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
				new[] { new GradientAlphaKey(0.0f, 0f), new GradientAlphaKey(0.42f, 0.25f), new GradientAlphaKey(0f, 1f) });
			colorOverLifetime.color = grad;

			var sizeOverLifetime = ps.sizeOverLifetime;
			sizeOverLifetime.enabled = true;
			sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.65f, 1f, 1.45f));

			return ps;
		}

		private static ParticleSystem CreateSmokeSystem(Transform parent, Material mat)
		{
			ParticleSystem ps = CreateBaseSystem(parent, "SmokeVfx", mat, 20);
			var main = ps.main;
			main.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.2f);
			main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
			main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
			main.startColor = new ParticleSystem.MinMaxGradient(
				new Color(0.22f, 0.22f, 0.22f, 0.6f),
				new Color(0.38f, 0.36f, 0.35f, 0.52f));

			var emission = ps.emission;
			emission.rateOverTime = 12f;

			var shape = ps.shape;
			shape.shapeType = ParticleSystemShapeType.Cone;
			shape.angle = 18f;
			shape.radius = 0.18f;
			shape.rotation = new Vector3(-90f, 0f, 0f);

			var colorOverLifetime = ps.colorOverLifetime;
			colorOverLifetime.enabled = true;
			var grad = new Gradient();
			grad.SetKeys(
				new[] { new GradientColorKey(new Color(0.3f, 0.3f, 0.3f), 0f), new GradientColorKey(new Color(0.16f, 0.16f, 0.16f), 1f) },
				new[] { new GradientAlphaKey(0.1f, 0f), new GradientAlphaKey(0.65f, 0.2f), new GradientAlphaKey(0f, 1f) });
			colorOverLifetime.color = grad;

			var sizeOverLifetime = ps.sizeOverLifetime;
			sizeOverLifetime.enabled = true;
			sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));

			return ps;
		}

		private static ParticleSystem CreateBaseSystem(Transform parent, string goName, Material mat, int maxParticles)
		{
			GameObject go = new GameObject(goName);
			go.transform.SetParent(parent, false);
			go.transform.localPosition = Vector3.zero;

			ParticleSystem ps = go.AddComponent<ParticleSystem>();
			var main = ps.main;
			main.playOnAwake = false;
			main.loop = true;
			main.maxParticles = maxParticles;
			main.simulationSpace = ParticleSystemSimulationSpace.World;

			ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
			if (renderer != null)
			{
				renderer.sharedMaterial = mat;
				renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
				renderer.receiveShadows = false;
			}

			ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
			return ps;
		}

		private static Material GetOrCreateParticleMaterial()
		{
			if (_sharedParticleMat != null)
			{
				return _sharedParticleMat;
			}

			Texture2D tex = GetOrCreateSoftCircleTexture();
			Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
			if (shader == null)
			{
				shader = Shader.Find("Particles/Standard Unlit");
			}
			if (shader == null)
			{
				shader = Shader.Find("Sprites/Default");
			}

			_sharedParticleMat = new Material(shader)
			{
				name = "WokVfx_ProceduralParticleMat",
				hideFlags = HideFlags.HideAndDontSave
			};

			if (_sharedParticleMat.HasProperty("_Surface"))
			{
				_sharedParticleMat.SetFloat("_Surface", 1f); // Transparent
			}
			if (_sharedParticleMat.HasProperty("_Blend"))
			{
				_sharedParticleMat.SetFloat("_Blend", 0f); // Alpha
			}
			if (_sharedParticleMat.HasProperty("_BaseMap"))
			{
				_sharedParticleMat.SetTexture("_BaseMap", tex);
			}
			if (_sharedParticleMat.HasProperty("_MainTex"))
			{
				_sharedParticleMat.SetTexture("_MainTex", tex);
			}
			_sharedParticleMat.renderQueue = 3000;
			return _sharedParticleMat;
		}

		private static Texture2D GetOrCreateSoftCircleTexture()
		{
			if (_sharedSoftCircleTex != null)
			{
				return _sharedSoftCircleTex;
			}

			const int size = 32;
			_sharedSoftCircleTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
			{
				name = "WokVfx_SoftCircle",
				wrapMode = TextureWrapMode.Clamp,
				filterMode = FilterMode.Bilinear,
				hideFlags = HideFlags.HideAndDontSave
			};

			float center = (size - 1) * 0.5f;
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					float dx = (x - center) / center;
					float dy = (y - center) / center;
					float dist = Mathf.Sqrt(dx * dx + dy * dy);
					float alpha = Mathf.Clamp01(1f - dist);
					alpha = alpha * alpha;
					_sharedSoftCircleTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
				}
			}

			_sharedSoftCircleTex.Apply(false, true);
			return _sharedSoftCircleTex;
		}
	}
}
