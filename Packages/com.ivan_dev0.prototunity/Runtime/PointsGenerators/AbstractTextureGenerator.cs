using UnityEngine;

namespace PrototUnity.PointsGenerators {
	public abstract class AbstractTextureGenerator : MonoBehaviour {
		protected static readonly int pointsID = Shader.PropertyToID("points");
		protected static readonly int typesID = Shader.PropertyToID("types");
		
		public abstract void GenerateTexture(RenderTexture texture, RenderTexture types);
	}
}