using System;
using PrototUnity.Utils;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PrototUnity.PointsGenerators.Utils {
	public abstract class ColorProvider : MonoBehaviour {
		public virtual Texture3D CreateColors(int width, int height, int depth) {
			var colors = BuildColors(width, height, depth, GetColor);
			return CreateTextureAndFillColor(width, height, depth, colors);
		}
		
		protected abstract Color GetColor(int x, int y, int z);
		
		protected static Texture3D CreateTextureAndFillColor(int width, int height, int depth, Color[] colors) {
			var texture = new Texture3D(width, height, depth, TextureFormat.ARGB32, false) {
				filterMode = FilterMode.Point,
				wrapMode = TextureWrapMode.Repeat,
				name = $"Texture3D_{width}x{height}x{depth}"
			};

			texture.SetPixels(colors);
			texture.Apply();
			return texture;
		}
		
		protected static Color[] BuildColors(int width, int height, int depth, Func<int, int, int, Color> getColor) {
			var colors = new Color[width * height * depth];

			for (var z = 0; z < depth; z++) {
				for (var y = 0; y < height; y++) {
					for (var x = 0; x < width; x++) {
						var index = x + y * width + z * width * height;
						colors[index] = getColor(x, y, z);
					}
				}
			}

			return colors;
		}
	}

	public class RandomColorProvider : ColorProvider {
		[SerializeField] private int seed = 0;

		public override Texture3D CreateColors(int width, int height, int depth) {
			return RandomUtils.WithNewSeed(seed, () => base.CreateColors(width, height, depth));
		}

		protected override Color GetColor(int x, int y, int z) {
			return RandomColor();
		}

		public static Texture3D CreateColors(int seed, int width, int height, int depth) {
			var colors = RandomUtils.WithNewSeed(seed, () => {
				return BuildColors(width, height, depth, (_, _, _) => RandomColor());
			});
			return CreateTextureAndFillColor(width, height, depth, colors);
		}

		private static Color RandomColor() {
			return Color.HSVToRGB(Random.value, 0.45f, 0.95f);
		}
	}
}