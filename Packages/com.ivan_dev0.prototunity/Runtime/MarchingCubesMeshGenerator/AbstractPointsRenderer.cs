using PrototUnity.PointsGenerators;
using UnityEngine;

namespace PrototUnity.MarchingCubesMeshGenerator {
	public abstract class AbstractPointsRenderer : MonoBehaviour {
		[SerializeField] protected PointsGenerator pointsGenerator;
		[SerializeField] protected AbstractVoxelBuilder voxelBuilder;
		[SerializeField] protected TexturePointType pointTypeToRender;
		
		protected Vector3 BoundSize => pointsGenerator.BoundSize;
		protected Vector3Int NumPointsPerAxis => pointsGenerator.NumPointsPerAxis;
		
		protected static readonly int pointsID = Shader.PropertyToID("points");
		protected static readonly int typesID = Shader.PropertyToID("types");
		protected static readonly int typeToRenderID = Shader.PropertyToID("typeToRender");
		
		protected virtual void BeforeVoxelBuilt() {}
		protected virtual void AfterVoxelBuilt(ComputeBuffer voxelsBuffer) {}
		
		private void OnEnable() {
			BeforeVoxelBuilt();
			voxelBuilder.VoxelsBuiltEvent += OnVoxelBuilt;
		}

		private void OnDisable() {
			voxelBuilder.VoxelsBuiltEvent -= OnVoxelBuilt;
			ReleaseBuffers();
		}

		private void OnVoxelBuilt(ComputeBuffer voxelsBuffer, TexturePointType pointType) {
			if (pointTypeToRender != pointType) return;
			AfterVoxelBuilt(voxelsBuffer);
		}

		protected abstract void ReleaseBuffers();
		
		void OnDestroy() {
			if (Application.isPlaying) {
				ReleaseBuffers();
			}
		}
	}
}