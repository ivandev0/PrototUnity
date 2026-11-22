using PrototUnity.Utils;
using UnityEngine;

namespace PrototUnity.PointsGenerators {
	public class RenderCube : AbstractTextureGenerator {
		[SerializeField] private ComputeShader computeShader;
		[SerializeField] private Vector3Int size;
		public Vector3Int Size => size;
		
		private static readonly int sizeID = Shader.PropertyToID("size");
		
		public override void GenerateTexture(RenderTexture texture, RenderTexture types) {
			computeShader.SetTexture(0, pointsID, texture);
			computeShader.SetTexture(0, typesID, types);
			computeShader.SetInts(textureSizeID, texture.width, texture.height, texture.volumeDepth);
			computeShader.SetInts(sizeID, size.x, size.y, size.z);
			computeShader.SetInt(typeToFillID, (int) pointType);

			ComputeHelper.Dispatch(computeShader, texture.width, texture.height, texture.volumeDepth);
		}
	}
}