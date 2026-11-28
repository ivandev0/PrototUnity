using UnityEngine;

namespace PrototUnity.PointsGenerators {
	public abstract class AbstractTextureUpdater : MonoBehaviour {
		[SerializeField] private TexturePointType pointType;
		public TexturePointType PointType => pointType;
		
		protected static readonly int pointsID = Shader.PropertyToID("points");
		protected static readonly int typesID = Shader.PropertyToID("types");
		protected static readonly int numPointsPerAxisID = Shader.PropertyToID("numPointsPerAxis");
		
		public abstract void UpdateTexture(RenderTexture texture, RenderTexture types);
	}
}