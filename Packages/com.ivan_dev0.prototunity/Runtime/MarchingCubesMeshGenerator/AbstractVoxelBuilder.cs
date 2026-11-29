using PrototUnity.PointsGenerators;
using UnityEngine;
using UnityEngine.Events;

namespace PrototUnity.MarchingCubesMeshGenerator {
	public abstract class AbstractVoxelBuilder : MonoBehaviour {
		[SerializeField] protected PointsGenerator pointsGenerator;
		[SerializeField] protected TexturePointType pointTypeToRender;
		
		protected Vector3Int NumPointsPerAxis => pointsGenerator.NumPointsPerAxis;
		
		protected static readonly int pointsID = Shader.PropertyToID("points");
		protected static readonly int typesID = Shader.PropertyToID("types");
		protected static readonly int dugAreaID = Shader.PropertyToID("dugArea");
		protected static readonly int showOnlyCavesID = Shader.PropertyToID("showOnlyCaves");
		protected static readonly int typeToRenderID = Shader.PropertyToID("typeToRender");

		public event UnityAction<ComputeBuffer, TexturePointType> VoxelsBuiltEvent = delegate { }; 
		
		protected virtual void BeforePointGeneration() {}
		protected virtual void AfterPointGeneration(PointsGenerator.GenerationType generationType) {}
		
		private void OnEnable() {
			BeforePointGeneration();
			pointsGenerator.PointsGeneratedEvent += OnPointsGenerated;
		}

		private void OnDisable() {
			pointsGenerator.PointsGeneratedEvent -= OnPointsGenerated;
			ReleaseBuffers();
		}

		private void OnPointsGenerated(TexturePointType pointType, PointsGenerator.GenerationType generationType) {
			AfterPointGeneration(generationType);
		}

		protected void OnVoxelsBuilt(ComputeBuffer buffer) {
			VoxelsBuiltEvent.Invoke(buffer, pointTypeToRender);
		}

		protected abstract void ReleaseBuffers();
		
		void OnDestroy() {
			if (Application.isPlaying) {
				ReleaseBuffers();
			}
		}
	}
}