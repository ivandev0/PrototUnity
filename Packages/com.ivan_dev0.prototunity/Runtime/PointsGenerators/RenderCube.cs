using PrototUnity.Utils;
using UnityEngine;

namespace PrototUnity.PointsGenerators {
	public class RenderCube : AbstractTextureGenerator {
		[SerializeField] private ComputeShader computeShader;
		[SerializeField] private uint size;
		public uint Size => size;
		
		private static readonly int textureSizeID = Shader.PropertyToID("textureSize");
		private static readonly int sizeID = Shader.PropertyToID("size");
		
		public override void GenerateTexture(RenderTexture texture, RenderTexture types) {
			computeShader.SetTexture(0, pointsID, texture);
			computeShader.SetTexture(0, typesID, types);
			computeShader.SetInt(textureSizeID, texture.width);
			computeShader.SetInt(sizeID, (int) size);
			computeShader.SetInt(typeToFillID, (int) pointType);

			ComputeHelper.Dispatch(computeShader, texture.width, texture.height, texture.volumeDepth);
		}
	}
}