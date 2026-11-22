using PrototUnity.Utils;
using UnityEngine;

namespace PrototUnity.PointsGenerators {
	public class FillUntilLevel : AbstractTextureGenerator {
		[SerializeField] private ComputeShader computeShader;
		[SerializeField] private uint level;
		public uint Level => level;
		
		private static readonly int heightID = Shader.PropertyToID("height");
		
		public override void GenerateTexture(RenderTexture texture, RenderTexture types) {
			computeShader.SetTexture(0, pointsID, texture);
			computeShader.SetTexture(0, typesID, types);
			computeShader.SetInts(textureSizeID, texture.width, texture.height, texture.volumeDepth);
			computeShader.SetInt(heightID, (int) level);
			computeShader.SetInt(typeToFillID, (int) pointType);

			ComputeHelper.Dispatch(computeShader, texture.width, texture.height, texture.volumeDepth);
		}
	}
}