using PrototUnity.CutThrough;
using UnityEngine;

namespace PrototUnity.MarchingCubesMeshGenerator.MeshVoxel {
	public class CaveView : MonoBehaviour {
		[SerializeField] private TargetHiddenNotifier notifier;
		[Tooltip("Renderer of the voxels that contain the caves")]
		[SerializeField] private VoxelBuilder[] voxelBuilders;

		private void OnEnable() {
			notifier.TargetBecomeHiddenEvent += OnTargetChangeVisibility;
		}

		private void OnDisable() {
			notifier.TargetBecomeHiddenEvent -= OnTargetChangeVisibility;
			foreach (var voxelBuilder in voxelBuilders) { 
				voxelBuilder.ShowOnlyCaves = false;
			}
		}

		private void OnTargetChangeVisibility(bool hidden) {
			foreach (var voxelBuilder in voxelBuilders) {
				voxelBuilder.ShowOnlyCaves = hidden;
			}
		}
	}
}
