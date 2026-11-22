using UnityEngine;

namespace PrototUnity.Utils {
	public static class VectorUtils {
		public static Vector3 Clamp01(this Vector3 vector) {
			return new Vector3(Mathf.Clamp01(vector.x), Mathf.Clamp01(vector.y), Mathf.Clamp01(vector.z));
		}
		
		public static Vector3Int RoundToInt(this Vector3 vector) {
			return new Vector3Int(Mathf.RoundToInt(vector.x), Mathf.RoundToInt(vector.y), Mathf.RoundToInt(vector.z));
		}
		
		public static Vector3Int CeilToInt(this Vector3 vector) {
			return new Vector3Int(Mathf.CeilToInt(vector.x), Mathf.CeilToInt(vector.y), Mathf.CeilToInt(vector.z));
		}
		
		public static Vector3 Divide(Vector3 a, Vector3 b) {
			return new Vector3(a.x / b.x, a.y / b.y, a.z / b.z);
		}
		
		public static Vector3 Divide(float a, Vector3 b) {
			return new Vector3(a / b.x, a / b.y, a / b.z);
		}
	}
}