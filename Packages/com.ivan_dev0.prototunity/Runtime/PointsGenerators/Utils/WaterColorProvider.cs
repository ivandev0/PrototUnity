using PrototUnity.Utils;
using UnityEngine;

namespace PrototUnity.PointsGenerators.Utils {
	public class WaterColorProvider : ColorProvider {
		[SerializeField] private int seed = 0;

		public override Texture3D CreateColors(int width, int height, int depth) {
			return RandomUtils.WithNewSeed(seed, () => base.CreateColors(width, height, depth));
		}

		protected override Color GetColor(int x, int y, int z) {
			return Color.HSVToRGB(0.516f, Random.Range(0.7f, 0.9f), Random.Range(0.7f, 0.9f));
		}
	}
}