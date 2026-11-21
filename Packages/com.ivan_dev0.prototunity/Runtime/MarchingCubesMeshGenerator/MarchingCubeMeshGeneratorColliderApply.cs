using UnityEngine;

namespace PrototUnity.MarchingCubesMeshGenerator { 
	[RequireComponent(typeof(MeshCollider))]
	public class MarchingCubeMeshGeneratorColliderApply : MonoBehaviour {
		[SerializeField] private MarchingCubeMeshGenerator meshGenerator;
		
		private MeshCollider meshCollider;

		private void OnEnable() {
			meshCollider = GetComponent<MeshCollider>();
			meshGenerator.MeshChangedEvent += OnMeshChangedEvent;
		}

		private void OnDisable() {
			meshGenerator.MeshChangedEvent -= OnMeshChangedEvent;
		}

		private void OnMeshChangedEvent(Mesh mesh) {
			meshCollider.sharedMesh = mesh; 
		}
	}
}