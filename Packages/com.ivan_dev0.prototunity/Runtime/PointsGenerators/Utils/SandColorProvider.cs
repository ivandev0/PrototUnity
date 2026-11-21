using PrototUnity.Utils;
using UnityEngine;

namespace PrototUnity.PointsGenerators.Utils {
	public class SandColorProvider : ColorProvider {
		[SerializeField] private int seed = 0;

		public override Texture3D CreateColors(int width, int height, int depth) {
			return RandomUtils.WithNewSeed(seed, () => base.CreateColors(width, height, depth));
		}

		protected override Color GetColor(int x, int y, int z) {
			return Color.HSVToRGB(57.0f / 360, Random.Range(0.65f, 0.75f), Random.Range(0.7f, 0.8f));
		}
	}
}