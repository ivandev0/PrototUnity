using UnityEngine;

namespace PrototUnity.MarchingCubesMeshGenerator {
	public abstract class MeshGeneratorBase : MonoBehaviour {
		[SerializeField] protected PointsGenerator pointsGenerator;
		
		protected Vector3 BoundSize => pointsGenerator.BoundSize;
		protected int NumPointsPerAxis => pointsGenerator.NumPointsPerAxis;
		
		protected virtual void BeforePointGeneration() {}
		protected virtual void AfterPointGeneration() {}
	}
	
	public abstract class AbstractMeshGenerator : MeshGeneratorBase {
		protected static readonly int pointsID = Shader.PropertyToID("points");
		protected static readonly int dugAreaID = Shader.PropertyToID("dugArea");
		
		private void OnEnable() {
			BeforePointGeneration();
			pointsGenerator.PointsGeneratedEvent += OnPointsGenerated;
		}

		private void OnDisable() {
			pointsGenerator.PointsGeneratedEvent -= OnPointsGenerated;
			ReleaseBuffers();
		}

		private void OnPointsGenerated() {
			AfterPointGeneration();
		}

		protected abstract void ReleaseBuffers();
		
		void OnDestroy() {
			if (Application.isPlaying) {
				ReleaseBuffers();
			}
		}

		
	}
}