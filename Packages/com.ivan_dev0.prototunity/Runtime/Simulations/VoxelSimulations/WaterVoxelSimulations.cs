using PrototUnity.PointsGenerators;
using PrototUnity.Utils;
using UnityEngine;

namespace PrototUnity.Simulations.VoxelSimulations {
	public class WaterVoxelSimulations : AbstractTextureUpdater {
		[SerializeField] private ComputeShader simulationShader;

		public override void UpdateTexture(RenderTexture texture, RenderTexture types) {
			simulationShader.SetTexture(0, pointsID, texture);
			simulationShader.SetTexture(0, typesID, types);
			simulationShader.SetInt(numPointsPerAxisID, texture.width);
			ComputeHelper.Dispatch(simulationShader, texture.width, texture.height, texture.volumeDepth);
		}
	}
}