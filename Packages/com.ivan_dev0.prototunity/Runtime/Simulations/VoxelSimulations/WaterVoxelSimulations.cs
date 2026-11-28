using PrototUnity.PointsGenerators;
using PrototUnity.Utils;
using UnityEngine;

namespace PrototUnity.Simulations.VoxelSimulations {
	public class WaterVoxelSimulations : AbstractTextureUpdater {
		[SerializeField] private ComputeShader simulationShader;
		[Tooltip("Amount of water that a point gets in one second. A full point has 1.")]
		[SerializeField] private float fillSpeed = 2f;

		private static readonly int deltaTimeID = Shader.PropertyToID("deltaTime");
		private static readonly int fillSpeedID = Shader.PropertyToID("fillSpeed");

		public override void UpdateTexture(RenderTexture texture, RenderTexture types) {
			simulationShader.SetTexture(0, pointsID, texture);
			simulationShader.SetTexture(0, typesID, types);
			simulationShader.SetInts(numPointsPerAxisID, texture.width, texture.height, texture.volumeDepth);
			simulationShader.SetFloat(deltaTimeID, Time.deltaTime);
			simulationShader.SetFloat(fillSpeedID, fillSpeed);
			ComputeHelper.Dispatch(simulationShader, texture.width, texture.height, texture.volumeDepth);
		}
	}
}
