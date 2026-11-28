using PrototUnity.CutThrough;
using UnityEngine;

namespace PrototUnity.MarchingCubesMeshGenerator.MeshVoxel {
	public class CaveView : MonoBehaviour {
		[SerializeField] private TargetHiddenNotifier notifier;
		[Tooltip("Renderer of the voxels that contain the caves")]
		[SerializeField] private VoxelPointsRenderer voxelRenderer;

		private void OnEnable() {
			notifier.TargetBecomeHiddenEvent += OnTargetChangeVisibility;
		}

		private void OnDisable() {
			notifier.TargetBecomeHiddenEvent -= OnTargetChangeVisibility;
			if (voxelRenderer != null) voxelRenderer.ShowOnlyCaves = false;
		}

		private void OnTargetChangeVisibility(bool hidden) {
			voxelRenderer.ShowOnlyCaves = hidden;
		}
	}
}
