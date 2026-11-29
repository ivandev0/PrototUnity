using PrototUnity.CutThrough;
using UnityEngine;

namespace PrototUnity.MarchingCubesMeshGenerator.MeshVoxel {
	public class CaveView : MonoBehaviour {
		[SerializeField] private TargetHiddenNotifier notifier;
		[Tooltip("Renderer of the voxels that contain the caves")]
		[SerializeField] private VoxelBuilder voxelBuilder;

		private void OnEnable() {
			notifier.TargetBecomeHiddenEvent += OnTargetChangeVisibility;
		}

		private void OnDisable() {
			notifier.TargetBecomeHiddenEvent -= OnTargetChangeVisibility;
			if (voxelBuilder != null) voxelBuilder.ShowOnlyCaves = false;
		}

		private void OnTargetChangeVisibility(bool hidden) {
			voxelBuilder.ShowOnlyCaves = hidden;
		}
	}
}
