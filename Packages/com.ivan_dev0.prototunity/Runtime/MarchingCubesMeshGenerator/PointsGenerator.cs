using System;
using System.Runtime.InteropServices;
using PrototUnity.PointsGenerators;
using PrototUnity.Utils;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Experimental.Rendering;

namespace PrototUnity.MarchingCubesMeshGenerator {
	public class PointsGenerator : MonoBehaviour {
		[SerializeField] private AbstractTextureGenerator[] textureGenerators;
		[SerializeField] private int numPointsPerAxis;
		[SerializeField] private Vector3 boundSize = Vector3.one;
		
		[SerializeField] private ComputeShader editShader;
		
		public Vector3 BoundSize => boundSize;
		public int NumPointsPerAxis => numPointsPerAxis;
		
		public event UnityAction PointsGeneratedEvent = delegate { };
		
		public struct Modification {
			public readonly Vector3 position;
			public readonly float before;
			public readonly float after;
		}
		
		[NonSerialized] public RenderTexture pointsBuffer;
		[NonSerialized] public RenderTexture pointsTypeBuffer;
		// Answers "was the point dug or not": 1 - the point was solid and became empty because of terraforming, 0 - otherwise
		[NonSerialized] public RenderTexture dugBuffer;
		[NonSerialized] public ComputeBuffer modifiedCellsBuffer;

		private bool wasInitialized;
		
		private static readonly int pointsID = Shader.PropertyToID("points");
		private static readonly int typesID = Shader.PropertyToID("types");
		private static readonly int dugAreaID = Shader.PropertyToID("dugArea");
		private static readonly int typeToModifyID = Shader.PropertyToID("typeToModify");
		private static readonly int textureSizeID = Shader.PropertyToID("textureSize");
		private static readonly int modifiedCellsID = Shader.PropertyToID("modifiedCells");
		private static readonly int brushCenterID = Shader.PropertyToID("brushCenter");
		private static readonly int brushRadiusID = Shader.PropertyToID("brushRadius");
		private static readonly int deltaTimeID = Shader.PropertyToID("deltaTime");
		private static readonly int weightID = Shader.PropertyToID("weight");

		private void OnDisable() {
			ReleaseBuffers();
		}

		public void Generate() {
			if (wasInitialized) {
				Debug.LogError($"{this.name} was already initialized!");
				return;
			}

			wasInitialized = true;
			pointsBuffer = TextureUtils.CreateClearTexture(
				NumPointsPerAxis, NumPointsPerAxis, NumPointsPerAxis, GraphicsFormat.R32_SFloat, "PointsTexture3D"
			);
			pointsTypeBuffer = TextureUtils.CreateClearTexture(
				NumPointsPerAxis, NumPointsPerAxis, NumPointsPerAxis, GraphicsFormat.R8_UInt, "PointsTypeTexture3D"
			);
			
			foreach (var textureGenerator in textureGenerators) { 
				textureGenerator.GenerateTexture(pointsBuffer, pointsTypeBuffer);
			}
			
			dugBuffer = TextureUtils.CreateClearTexture(
				pointsBuffer.width, pointsBuffer.height, pointsBuffer.volumeDepth, GraphicsFormat.R8_UInt, "DugTexture3D"
			);
			editShader.SetTexture(0, pointsID, pointsBuffer);
			editShader.SetTexture(0, typesID, pointsTypeBuffer);
			editShader.SetTexture(0, dugAreaID, dugBuffer);
			
			var numberOfCubesPerAxis = NumPointsPerAxis - 1;
			var numVoxels = numberOfCubesPerAxis * numberOfCubesPerAxis * numberOfCubesPerAxis;

			modifiedCellsBuffer = new ComputeBuffer(numVoxels, Marshal.SizeOf<Modification>(), ComputeBufferType.Append);
			editShader.SetBuffer(0, modifiedCellsID, modifiedCellsBuffer);
			PointsGeneratedEvent.Invoke();
		}
		
		public void Terraform(Vector3 point, TexturePointType type, float terraformWeight, float terraformRadius) {
			modifiedCellsBuffer.SetCounterValue(0);
			
			var boundsSize = BoundSize.x;
			var textureSize = NumPointsPerAxis;
			var worldSizeInOnePixel = boundsSize / textureSize;
			var terraformPixelRadius = Mathf.CeilToInt(terraformRadius / worldSizeInOnePixel);
			var texturePosition = GetTexturePosition(point, textureSize, boundsSize);
			editShader.SetInt(typeToModifyID, (int) type);
			editShader.SetInt(textureSizeID, textureSize);
			editShader.SetInts(brushCenterID, texturePosition.x, texturePosition.y, texturePosition.z);
			editShader.SetInt(brushRadiusID, terraformPixelRadius);
			editShader.SetFloat(deltaTimeID, Time.deltaTime);
			editShader.SetFloat(weightID, terraformWeight);
			
			ComputeHelper.Dispatch(editShader, textureSize, textureSize, textureSize);
		
			PointsGeneratedEvent.Invoke();
		}
		
		private static Vector3Int GetTexturePosition(Vector3 worldPosition, int textureSize, float cubeSize) {
			var textureNormalizedCoordinates = ((worldPosition + Vector3.one * (cubeSize * 0.5f)) / cubeSize).Clamp01();
			return (textureNormalizedCoordinates * (textureSize - 1)).RoundToInt();
		}
		
		private void ReleaseBuffers() {
			pointsBuffer.Release();
			dugBuffer.Release();
			modifiedCellsBuffer.Release();
		}
		
		public interface ISaveData {}
		private class SaveData : ISaveData {
			private readonly RenderTexture points;
			private readonly RenderTexture dug;
			
			public SaveData(RenderTexture points, RenderTexture dug) {
				this.points = Copy(points);
				this.dug = Copy(dug);
			}
			
			public RenderTexture GetPoints() => Copy(points);
			public RenderTexture GetDug() => Copy(dug);

			private static RenderTexture Copy(RenderTexture texture) {
				var copy = new RenderTexture(texture);
				copy.Create();
				Graphics.CopyTexture(texture, copy);
				return copy;
			}
		}

		public ISaveData Save() {
			return new SaveData(pointsBuffer, dugBuffer);
		}

		public void Load(ISaveData data) {
			var saveData = (SaveData) data;
			pointsBuffer.Release();
			dugBuffer.Release();
			pointsBuffer = saveData.GetPoints();
			dugBuffer = saveData.GetDug();
			PointsGeneratedEvent.Invoke();
		}
	}
}