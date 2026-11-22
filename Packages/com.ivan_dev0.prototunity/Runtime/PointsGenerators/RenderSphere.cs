using System;
using PrototUnity.Utils;
using UnityEngine;

namespace PrototUnity.PointsGenerators {
	public class RenderSphere : AbstractTextureGenerator {
		[SerializeField] private ComputeShader computeShader;
		[SerializeField] private float radius;
		
		private static readonly int radiusID = Shader.PropertyToID("radius");

		public override void GenerateTexture(RenderTexture texture, RenderTexture types) {
			computeShader.SetTexture(0, pointsID, texture);
			computeShader.SetTexture(0, typesID, types);
			computeShader.SetInts(textureSizeID, texture.width, texture.height, texture.volumeDepth);
			computeShader.SetFloat(radiusID, radius);
			computeShader.SetInt(typeToFillID, (int) pointType);
			
			ComputeHelper.Dispatch(computeShader, texture.width, texture.height, texture.volumeDepth);
		}
	}
}