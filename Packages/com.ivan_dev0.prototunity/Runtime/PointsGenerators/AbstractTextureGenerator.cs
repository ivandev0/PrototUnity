using UnityEngine;

namespace PrototUnity.PointsGenerators {
	public abstract class AbstractTextureGenerator : MonoBehaviour {
		public abstract void GenerateTexture(RenderTexture texture);
	}
}