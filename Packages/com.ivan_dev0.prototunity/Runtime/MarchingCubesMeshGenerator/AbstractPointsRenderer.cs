using UnityEngine;

namespace PrototUnity.MarchingCubesMeshGenerator {
	public abstract class AbstractPointsRenderer : MonoBehaviour {
		[SerializeField] protected PointsGenerator pointsGenerator;
		
		protected Vector3 BoundSize => pointsGenerator.BoundSize;
		protected int NumPointsPerAxis => pointsGenerator.NumPointsPerAxis;
		
		protected static readonly int pointsID = Shader.PropertyToID("points");
		protected static readonly int dugAreaID = Shader.PropertyToID("dugArea");
		
		protected virtual void BeforePointGeneration() {}
		protected virtual void AfterPointGeneration() {}
		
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