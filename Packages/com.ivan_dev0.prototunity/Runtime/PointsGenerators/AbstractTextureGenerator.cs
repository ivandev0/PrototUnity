using UnityEngine;

namespace PrototUnity.PointsGenerators {
	public enum TexturePointType {
		Air, Ground, Water
	}
	
	public abstract class AbstractTextureGenerator : MonoBehaviour {
		[SerializeField] protected TexturePointType pointType = TexturePointType.Ground;
		public TexturePointType PointType => pointType;
		
		protected static readonly int pointsID = Shader.PropertyToID("points");
		protected static readonly int typesID = Shader.PropertyToID("types");
		protected static readonly int textureSizeID = Shader.PropertyToID("textureSize");
		protected static readonly int typeToFillID = Shader.PropertyToID("typeToFill");
		
		public abstract void GenerateTexture(RenderTexture texture, RenderTexture types);
	}
}