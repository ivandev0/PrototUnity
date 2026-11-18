using UnityEngine;

namespace PrototUnity.MarchingCubesMeshGenerator.RegularMesh { 
	[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
	public class RegularMeshGenerator : MonoBehaviour {
		[SerializeField] private MarchingCubeMeshGenerator meshGenerator;
		private MeshFilter meshFilter;
		private MeshCollider meshCollider;

		private void OnEnable() {
			meshFilter = GetComponent<MeshFilter>();
			meshCollider = GetComponent<MeshCollider>();
			meshGenerator.MeshChangedEvent += OnMeshChangedEvent;
		}

		private void OnMeshChangedEvent(Mesh mesh) {
			meshCollider.sharedMesh = mesh; 
			meshFilter.mesh = mesh;
		}
	}
}