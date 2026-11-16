using PrototUnity.PointsGenerators;
using UnityEngine;
using UnityEngine.Events;

namespace PrototUnity.MarchingCubesMeshGenerator {
	public class PointsGenerator : MonoBehaviour {
		[SerializeField] private AbstractTextureGenerator textureGenerator;
		[SerializeField] private Vector3 boundSize = Vector3.one;
		
		public Vector3 BoundSize => boundSize;
		public int NumPointsPerAxis => textureGenerator.NumPointsPerAxis;
		
		public event UnityAction PointsGenerated = delegate { };

		private RenderTexture pointsBuffer;

		private void OnEnable() {
			Generate();
		}

		private void OnDisable() {
			ReleaseBuffers();
		}

		public RenderTexture GetPoints() {
			if (pointsBuffer == null) Generate();
			return pointsBuffer;
		}

		private void Generate() {
			pointsBuffer = textureGenerator.GenerateTexture();
			PointsGenerated.Invoke();
		}
		
		private void ReleaseBuffers() {
			pointsBuffer.Release();
		}
	}
}