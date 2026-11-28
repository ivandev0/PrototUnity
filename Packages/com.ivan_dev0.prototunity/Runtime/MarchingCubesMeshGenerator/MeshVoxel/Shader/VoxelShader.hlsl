#ifndef VOXELS
#define VOXELS

#include "Packages/com.ivan_dev0.prototunity/Runtime/CutThrough/Shader/CutThrough.hlsl"
#include "Packages/com.ivan_dev0.prototunity/Runtime/MarchingCubesMeshGenerator/MeshVoxel/Compute/ImmutableVoxelBuffer.hlsl"

Texture3D colors;
Texture2D<float> heights;

uint3 IdToCoord(uint instanceID)
{
    return voxels[instanceID].id;
}

// Same idea as `CutThrough_float`, but instead of discarding pixels it scales down voxels inside the cut through.
// `voxelPosition` is the result of `GetVoxelPosition`, `visiblePosition` is the result of `HideFacesInsideVolume`.
void GetVoxelPositionScaled_float(float3 positionOS, float3 voxelPosition, float3 visiblePosition, out float3 scaledPosition)
{
    scaledPosition = visiblePosition;
// Keep the shadow caster untouched, so light does not pass through the scaled voxels
#if !defined(SHADERPASS) || !defined(SHADERPASS_SHADOWCASTER) || SHADERPASS != SHADERPASS_SHADOWCASTER
    float3 center = voxelPosition - positionOS;
    float scale = 1 - GetCutThroughAmount(center);
    // Show all faces if the voxel is scaled down
    if (scale < 1)
    {
        // Note: if `softness == 0` then we will not see the faces of full neighbouring voxels.
        // To fix it add `|| GetCutThroughAmount(center + normalWS) > 0` condition.
        scaledPosition = center + positionOS * scale;
    }
#endif
}

void GetVoxelPosition_float(uint instanceId, float3 positionOS, out float3 voxelPosition)
{
    uint3 coord = IdToCoord(instanceId);
    float height = heights.Load(int3(coord[0], coord[2], 0));
    voxelPosition = positionOS * getVoxelScale(coord) + voxelPositionWS(voxels[instanceId]) + float3(0, height, 0);
}

void HideFacesInsideVolume_float(uint instanceId, float3 positionWS, float3 normalWS, out float3 voxelPosition)
{
    uint3 coord = IdToCoord(instanceId);
    int3 neighbor = coord + int3(round(normalWS));
    bool neighborIsInside = all(neighbor >= 0) && all(neighbor < numPointsPerAxis);
    // A face between two voxels is visible if one of the voxels is scaled down
    bool bothAreFull = getVoxelScale(coord) >= 1 && getVoxelScale(neighbor) >= 1;
    bool faceMustBeHidden = neighborIsInside && points[neighbor] > 0 && types[neighbor] == types[coord] && bothAreFull;
    // Hide face if it is completely inside the mesh, so we don't see them with cut through
    voxelPosition = faceMustBeHidden ? float3(0, 0, 0) : positionWS;
}

void GetColor_float(uint instanceID, out float4 color)
{
    uint3 coord = IdToCoord(instanceID);
    color = colors[coord];
}

#endif // VOXELS