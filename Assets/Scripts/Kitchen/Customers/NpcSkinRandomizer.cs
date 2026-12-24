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

		private void Start()
		{
			BlobShadowFollower.AttachIfMissing(transform, 0.92f, 0.025f);

			if (GetComponent<CustomerAgent>() == null && GetComponent<OjolDriverAgent>() == null)
			{
				Animator anim = GetComponentInChildren<Animator>();
				if (anim != null && anim.runtimeAnimatorController != null && anim.layerCount > 0)
				{
					AnimatorStateInfo state = anim.GetCurrentAnimatorStateInfo(0);
					if (state.fullPathHash != 0)
					{
						anim.Play(state.fullPathHash, 0, Random.value);
					}
				}
			}
		}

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
				if (r == null || r is ParticleSystemRenderer || r.name == "BlobShadow") continue;
				if (r.sharedMaterial != null && r.sharedMaterial.name == "Mat_BlobShadow") continue;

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
