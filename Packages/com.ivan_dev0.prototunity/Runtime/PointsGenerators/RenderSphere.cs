using PrototUnity.Utils;
using UnityEngine;

namespace PrototUnity.PointsGenerators {
	public class RenderSphere : AbstractTextureGenerator {
		[SerializeField] private ComputeShader computeShader;
		[SerializeField] private float radius;

		private static readonly int pointsID = Shader.PropertyToID("points");
		private static readonly int textureSizeID = Shader.PropertyToID("textureSize");
		private static readonly int radiusID = Shader.PropertyToID("radius");

		public override void GenerateTexture(RenderTexture texture) {
			computeShader.SetTexture(0, pointsID, texture);
			computeShader.SetInt(textureSizeID, texture.width);
			computeShader.SetFloat(radiusID, radius);
			
			ComputeHelper.Dispatch(computeShader, texture.width, texture.height, texture.volumeDepth);
		}
	}
}