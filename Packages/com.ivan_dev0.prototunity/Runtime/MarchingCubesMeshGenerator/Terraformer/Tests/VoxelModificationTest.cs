using PrototUnity.MarchingCubesMeshGenerator.MeshVoxel;
using UnityEngine;

namespace PrototUnity.MarchingCubesMeshGenerator.Terraformer.Tests {
	internal class VoxelModificationTest : MonoBehaviour {
		[SerializeField] private VoxelPointsRenderer voxelPointsRenderer;
		[SerializeField] private GameObject prefab;

		private Matrix4x4 scaling;

		private void OnEnable() {
			scaling = Matrix4x4.Scale(voxelPointsRenderer.Scale);
			voxelPointsRenderer.VoxelsModifiedEvent += OnVoxelsModifiedEvent;
		}

		private void OnDisable() {
			voxelPointsRenderer.VoxelsModifiedEvent -= OnVoxelsModifiedEvent;
		}

		private void OnVoxelsModifiedEvent(PointsGenerator.Modification[] modifications) {
			foreach (var modification in modifications) {
				if (modification is { before: > 0, after: <= 0 }) {
					var newObject = Instantiate(prefab);
					var cube = newObject.transform.GetChild(0);
					cube.localPosition = modification.position;
					newObject.transform.localScale = scaling.MultiplyVector(Vector3.one);
				}
			}
		}
	}
}