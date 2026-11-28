using PrototUnity.PointsGenerators;
using UnityEngine;

namespace PrototUnity.MarchingCubesMeshGenerator {
	public abstract class AbstractPointsRenderer : MonoBehaviour {
		[SerializeField] protected PointsGenerator pointsGenerator;
		[SerializeField] protected TexturePointType pointTypeToRender;
		
		protected Vector3 BoundSize => pointsGenerator.BoundSize;
		protected Vector3Int NumPointsPerAxis => pointsGenerator.NumPointsPerAxis;
		
		protected static readonly int pointsID = Shader.PropertyToID("points");
		protected static readonly int typesID = Shader.PropertyToID("types");
		protected static readonly int dugAreaID = Shader.PropertyToID("dugArea");
		protected static readonly int showOnlyCavesID = Shader.PropertyToID("showOnlyCaves");
		protected static readonly int typeToRenderID = Shader.PropertyToID("typeToRender");
		
		protected virtual void BeforePointGeneration() {}
		protected virtual void AfterPointGeneration() {}
		
		private void OnEnable() {
			BeforePointGeneration();
			pointsGenerator.PointsGeneratedEvent += OnPointsGenerated;
			if (pointsGenerator.WasInitialized) {
				OnPointsGenerated(pointTypeToRender);
			}
		}

		private void OnDisable() {
			pointsGenerator.PointsGeneratedEvent -= OnPointsGenerated;
			ReleaseBuffers();
		}

		private void OnPointsGenerated(TexturePointType pointType) {
			if (pointType != pointTypeToRender) return;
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