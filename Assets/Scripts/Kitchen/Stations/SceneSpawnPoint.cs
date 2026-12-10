using UnityEngine;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Penanda titik spawn player saat berpindah scene (depan pintu Kios, dalam/depan Warung, dll.).
	/// Arah hadap player otomatis mengikuti panah biru (Z+ / Forward) dari objek ini.
	/// </summary>
	public class SceneSpawnPoint : MonoBehaviour
	{
		[Tooltip("ID unik titik spawn ini, misal: Front_Kios, Front_Warung, Inside_Kios, Inside_Warung")]
		[SerializeField] private string spawnId = "Default";

		[Tooltip("Centang jika ini adalah titik spawn cadangan bila ID tidak ditemukan.")]
		[SerializeField] private bool isDefaultSpawn;

		public string SpawnId => spawnId;
		public bool IsDefaultSpawn => isDefaultSpawn;

		private void OnDrawGizmos()
		{
			Gizmos.color = isDefaultSpawn ? new Color(0.2f, 0.9f, 0.4f, 0.85f) : new Color(0.2f, 0.8f, 1f, 0.85f);
			Vector3 pos = transform.position + Vector3.up * 0.1f;
			Gizmos.DrawWireSphere(pos, 0.35f);

			// Panah arah hadap player saat spawn
			Vector3 forwardEnd = pos + transform.forward * 0.9f;
			Gizmos.DrawLine(pos, forwardEnd);
			Gizmos.DrawSphere(forwardEnd, 0.08f);
		}
	}
}