using System;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
	public enum AmbientRouteCategory
	{
		AllVehicles = 0,
		MotorcycleOnly = 1,
		Pedestrian = 2
	}

	[Serializable]
	public struct AmbientWaypoint
	{
		public Vector3 position;
		[Range(0.25f, 1f)] public float speedMultiplier;
		[Range(0f, 1f)] public float idleChance;

		public AmbientWaypoint(Vector3 pos, float speedMult = 1f, float idleProb = 0f)
		{
			position = pos;
			speedMultiplier = speedMult;
			idleChance = idleProb;
		}
	}

	[Serializable]
	public class AmbientWaypointRoute
	{
		public string routeName = "Route";
		public AmbientRouteCategory category = AmbientRouteCategory.AllVehicles;
		public bool closedLoop = true;
		public AmbientWaypoint[] waypoints = Array.Empty<AmbientWaypoint>();
	}

	[Serializable]
	public struct VehicleSimState
	{
		public bool isActive;
		public bool isMotorcycle;
		public int prefabIndex;
		public int routeIndex;
		public int segmentIndex;
		public float segmentProgress;
		public Vector3 worldPos;
		public Vector3 forwardDir;
		public float currentSpeed;
		public float baseSpeed;
		public float steerInput;
		public float waitTimer;
		public bool isStopped;
	}

	[Serializable]
	public struct PedestrianSimState
	{
		public bool isActive;
		public int skinIndex;
		public int routeIndex;
		public int segmentIndex;
		public float segmentProgress;
		public Vector3 worldPos;
		public Vector3 forwardDir;
		public float currentSpeed;
		public float baseSpeed;
		public float waitTimer;
		public bool isStopped;
		public Vector3 lateralAvoidOffset;
	}
}
