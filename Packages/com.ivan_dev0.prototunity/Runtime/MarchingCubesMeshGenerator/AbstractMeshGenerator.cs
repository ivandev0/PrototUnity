using System;
using System.Runtime.InteropServices;
using PrototUnity.PointsGenerators;
using PrototUnity.Utils;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace PrototUnity.MarchingCubesMeshGenerator {
	public abstract class MeshGeneratorBase : MonoBehaviour {
		public event UnityAction<Mesh> MeshChangedEvent = delegate {};
		protected void OnMeshChanged(Mesh mesh) => MeshChangedEvent?.Invoke(mesh);
		
		public void Generate() {
			BeforePointGeneration();
			GeneratePoints();
			AfterPointGeneration();
			
			BeforeMeshGeneration();
			GenerateMesh();
			AfterMeshGeneration();
		}
		
		protected virtual void BeforePointGeneration() {}
		protected abstract void GeneratePoints();
		protected virtual void AfterPointGeneration() {}
		
		protected virtual void BeforeMeshGeneration() {}
		protected abstract void GenerateMesh();
		protected virtual void AfterMeshGeneration() {}

		public abstract void Terraform(Vector3 point, float terraformWeight, float terraformRadius);

		public interface ISaveData {}
		public abstract ISaveData Save();
		public abstract void Load(ISaveData data);
	}
	
	public abstract class AbstractMeshGenerator : MeshGeneratorBase {
		[SerializeField] protected AbstractTextureGenerator textureGenerator;
		
		[SerializeField] private Vector3 boundSize = Vector3.one;
		public Vector3 BoundSize => boundSize;
		
		[SerializeField] private ComputeShader editShader;
		[SerializeField] private ComputeShader triangleShader;

		private struct Triangle {
			private Vector3 vertexC;
			private Vector3 vertexB;
			private Vector3 vertexA;

			public Vector3 this[int i]
			{
				get
				{
					return i switch {
						0 => vertexA,
						1 => vertexB,
						2 => vertexC,
						_ => throw new ArgumentOutOfRangeException($"{i}")
					};
				}
			}
		};
		
		public struct Modification {
			public readonly Vector3 position;
			public readonly float before;
			public readonly float after;
		}
		
		protected RenderTexture pointsBuffer;
		// Answers "was the point dug or not": 1 - the point was solid and became empty because of terraforming, 0 - otherwise
		protected RenderTexture dugBuffer;
		private ComputeBuffer trianglesBuffer;
		private ComputeBuffer triCountBuffer;
		protected ComputeBuffer modifiedCellsBuffer;

		protected Mesh mesh;
		
		protected int NumPointsPerAxis => textureGenerator.NumPointsPerAxis;
		
		protected static readonly int pointsID = Shader.PropertyToID("points");
		protected static readonly int dugAreaID = Shader.PropertyToID("dugArea");
		private static readonly int textureSizeID = Shader.PropertyToID("textureSize");
		private static readonly int modifiedCellsID = Shader.PropertyToID("modifiedCells");
		private static readonly int brushCenterID = Shader.PropertyToID("brushCenter");
		private static readonly int brushRadiusID = Shader.PropertyToID("brushRadius");
		private static readonly int deltaTimeID = Shader.PropertyToID("deltaTime");
		private static readonly int weightID = Shader.PropertyToID("weight");
		private static readonly int trianglesID = Shader.PropertyToID("triangles");
		private static readonly int numPointsPerAxisID = Shader.PropertyToID("numPointsPerAxis");
		
		protected virtual void Awake() {
			Generate();
		}

		protected sealed override void GeneratePoints() {
			pointsBuffer = textureGenerator.GenerateTexture();
			dugBuffer = TextureUtils.CreateClearTexture(
				pointsBuffer.width, pointsBuffer.height, pointsBuffer.volumeDepth, GraphicsFormat.R8_UInt, "DugTexture3D"
			);
			
			InitTextures();
			CreateBuffers();
		}

		private void InitTextures() {
			triangleShader.SetTexture(0, pointsID, pointsBuffer);
			editShader.SetTexture(0, pointsID, pointsBuffer);
			editShader.SetTexture(0, dugAreaID, dugBuffer);
		}

		private void CreateBuffers() {
			var numberOfCubesPerAxis = NumPointsPerAxis - 1;
			var numVoxels = numberOfCubesPerAxis * numberOfCubesPerAxis * numberOfCubesPerAxis;
			var maxTriangleCount = numVoxels * 5;

			trianglesBuffer = new ComputeBuffer(maxTriangleCount, Marshal.SizeOf(typeof(Triangle)), ComputeBufferType.Append);
			triCountBuffer = new ComputeBuffer(1, sizeof(int), ComputeBufferType.Raw);

			modifiedCellsBuffer = new ComputeBuffer(numVoxels, Marshal.SizeOf<Modification>(), ComputeBufferType.Append);
			editShader.SetBuffer(0, modifiedCellsID, modifiedCellsBuffer);
		}

		protected sealed override void GenerateMesh() {
			GenerateTriangles();
			GenerateMarchingMesh();
		}
		
		private void GenerateTriangles() {
			var numberOfCubesPerAxis = NumPointsPerAxis - 1;

			trianglesBuffer.SetCounterValue(0);
			triangleShader.SetBuffer(0, trianglesID, trianglesBuffer);
			triangleShader.SetInts(numPointsPerAxisID, NumPointsPerAxis, NumPointsPerAxis, NumPointsPerAxis);

			ComputeHelper.Dispatch(triangleShader, numberOfCubesPerAxis, numberOfCubesPerAxis, numberOfCubesPerAxis);
		}

		private void GenerateMarchingMesh() {
			// Get number of triangles in the triangle buffer
			ComputeBuffer.CopyCount(trianglesBuffer, triCountBuffer, 0);
			int[] triCountArray = { 0 };
			triCountBuffer.GetData(triCountArray);
			var numTris = triCountArray[0];

			// Get triangle data from shader
			var tris = new Triangle[numTris];
			trianglesBuffer.GetData(tris, 0, 0, numTris);

			mesh = new Mesh {
				indexFormat = IndexFormat.UInt32
			};
			var vertices = new Vector3[numTris * 3];
			var meshTriangles = new int[numTris * 3];

			for (var i = 0; i < numTris; i++) {
				for (var j = 0; j < 3; j++) {
					meshTriangles[i * 3 + j] = i * 3 + j;
					vertices[i * 3 + j] = Vector3.Scale(tris[i][j] / NumPointsPerAxis, BoundSize);
				}
			}

			mesh.vertices = vertices;
			mesh.triangles = meshTriangles;

			mesh.RecalculateNormals();
		}

		public abstract void Render();

		public sealed override void Terraform(Vector3 point, float terraformWeight, float terraformRadius) {
			modifiedCellsBuffer.SetCounterValue(0);
			
			var boundsSize = BoundSize.x;
			var textureSize = NumPointsPerAxis;
			var worldSizeInOnePixel = boundsSize / textureSize;
			var terraformPixelRadius = Mathf.CeilToInt(terraformRadius / worldSizeInOnePixel);
			var texturePosition = GetTexturePosition(point, textureSize, boundsSize);
			editShader.SetInt(textureSizeID, textureSize);
			editShader.SetInts(brushCenterID, texturePosition.x, texturePosition.y, texturePosition.z);
			editShader.SetInt(brushRadiusID, terraformPixelRadius);
			editShader.SetFloat(deltaTimeID, Time.deltaTime);
			editShader.SetFloat(weightID, terraformWeight);
			
			ComputeHelper.Dispatch(editShader, textureSize, textureSize, textureSize);
		
			BeforeMeshGeneration();
			GenerateMesh();
			AfterMeshGeneration();
		}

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

		public override ISaveData Save() {
			return new SaveData(pointsBuffer, dugBuffer);
		}

		public override void Load(ISaveData data) {
			var saveData = (SaveData) data;
			pointsBuffer.Release();
			dugBuffer.Release();
			pointsBuffer = saveData.GetPoints();
			dugBuffer = saveData.GetDug();
			InitTextures();
			AfterPointGeneration();
			
			BeforeMeshGeneration();
			GenerateMesh();
			AfterMeshGeneration();
		}

		protected virtual void ReleaseBuffers() {
			pointsBuffer.Release();
			dugBuffer.Release();
			triCountBuffer.Release();
			trianglesBuffer.Release();
			modifiedCellsBuffer.Release();
		}
		
		private static Vector3Int GetTexturePosition(Vector3 worldPosition, int textureSize, float cubeSize) {
			var textureNormalizedCoordinates = ((worldPosition + Vector3.one * (cubeSize * 0.5f)) / cubeSize).Clamp01();
			return (textureNormalizedCoordinates * (textureSize - 1)).RoundToInt();
		}
		
		void OnDestroy() {
			if (Application.isPlaying) {
				ReleaseBuffers();
			}
		}

		private void OnDisable() {
			ReleaseBuffers();
		}
	}
}