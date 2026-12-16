using UnityEngine;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Applies a random palette skin Material across all body Renderers on an NPC,
	/// avoiding consecutive duplicate skins when spawned. Reusable for Kios & Town pedestrians.
	/// </summary>
	public class NpcSkinRandomizer : MonoBehaviour
	{
		[SerializeField] private Material[] skinMaterials;

		public int LastAppliedIndex { get; private set; } = -1;
		public Material[] SkinMaterials => skinMaterials;

		public void SetSkinMaterials(Material[] materials)
		{
			skinMaterials = materials;
		}

		public int ApplyRandomSkin(int avoidIndex = -1)
		{
			if (skinMaterials == null || skinMaterials.Length == 0)
			{
				return -1;
			}

			int chosen = PickIndex(avoidIndex);
			return ApplySkinIndex(chosen) ? chosen : -1;
		}

		public bool ApplySkinIndex(int index)
		{
			if (skinMaterials == null || index < 0 || index >= skinMaterials.Length || skinMaterials[index] == null)
			{
				return false;
			}

			Material targetMat = skinMaterials[index];
			Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
			for (int i = 0; i < renderers.Length; i++)
			{
				Renderer r = renderers[i];
				if (r == null || r is ParticleSystemRenderer) continue;

				Material[] mats = r.sharedMaterials;
				if (mats == null || mats.Length <= 1)
				{
					r.sharedMaterial = targetMat;
				}
				else
				{
					for (int m = 0; m < mats.Length; m++)
					{
						mats[m] = targetMat;
					}
					r.sharedMaterials = mats;
				}
			}

			LastAppliedIndex = index;
			return true;
		}

		private int PickIndex(int avoidIndex)
		{
			int len = skinMaterials.Length;
			if (len == 1) return 0;

			int idx = Random.Range(0, len);
			if (idx == avoidIndex)
			{
				idx = (idx + Random.Range(1, len)) % len;
			}
			return idx;
		}
	}
}
