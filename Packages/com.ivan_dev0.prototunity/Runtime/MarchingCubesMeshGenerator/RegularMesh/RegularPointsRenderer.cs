using UnityEngine;

namespace PrototUnity.MarchingCubesMeshGenerator.RegularMesh { 
	[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
	public class RegularPointsRenderer : MonoBehaviour {
		[SerializeField] private MarchingCubeMeshGenerator meshGenerator;
		private MeshFilter meshFilter;

		private void OnEnable() {
			meshFilter = GetComponent<MeshFilter>();
			meshGenerator.MeshChangedEvent += OnMeshChangedEvent;
		}

		private void OnMeshChangedEvent(Mesh mesh) {
			meshFilter.mesh = mesh;
		}
	}
}