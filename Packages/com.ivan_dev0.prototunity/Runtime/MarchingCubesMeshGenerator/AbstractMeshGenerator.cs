using UnityEngine;

namespace PrototUnity.MarchingCubesMeshGenerator {
	public abstract class MeshGeneratorBase : MonoBehaviour {
		[SerializeField] protected PointsGenerator pointsGenerator;
		[SerializeField] protected MarchingCubeMeshGenerator meshGenerator;
		
		protected Vector3 BoundSize => pointsGenerator.BoundSize;
		protected int NumPointsPerAxis => pointsGenerator.NumPointsPerAxis;

		protected Mesh mesh;

		protected void Generate() {
			BeforePointGeneration();
			AfterPointGeneration();
		}
		
		protected virtual void BeforePointGeneration() {}
		protected virtual void AfterPointGeneration() {}
		
		protected virtual void AfterMeshGeneration() {}
	}
	
	public abstract class AbstractMeshGenerator : MeshGeneratorBase {
		protected static readonly int pointsID = Shader.PropertyToID("points");
		protected static readonly int dugAreaID = Shader.PropertyToID("dugArea");
		
		protected void OnEnable() {
			pointsGenerator.PointsGeneratedEvent += OnPointsGenerated;
			meshGenerator.MeshChangedEvent += OnMeshChanged;
		}

		private void OnDisable() {
			pointsGenerator.PointsGeneratedEvent -= OnPointsGenerated;
			meshGenerator.MeshChangedEvent -= OnMeshChanged;
			ReleaseBuffers();
		}

		private void OnPointsGenerated() {
			Generate();
		}

		private void OnMeshChanged(Mesh newMesh) {
			mesh = newMesh;
			AfterMeshGeneration();
		}

		public abstract void Render();

		protected abstract void ReleaseBuffers();
		
		void OnDestroy() {
			if (Application.isPlaying) {
				ReleaseBuffers();
			}
		}

		
	}
}