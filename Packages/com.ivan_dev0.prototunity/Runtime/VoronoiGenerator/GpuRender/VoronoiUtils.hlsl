#ifndef VORONOI
#define VORONOI

#include "Packages/com.ivan_dev0.prototunity/Runtime/MarchingCubesMeshGenerator/MeshVoxel/Compute/VoxelUtils.compute"

struct VoronoiCell
{
    uint vertexCount;
    uint vertexStart;
};

StructuredBuffer<Voxel> idsToRender;
StructuredBuffer<VoronoiCell> cells;
StructuredBuffer<float3> vertices;
Texture3D colors;
float4 colorSize; // TODO replace with numPointsPerAxis

void GetVoxelPosition_float(float3 meshPositionOS, uint instanceID, uint vertexID, out float3 result)
{
    uint idOfCell = voxelIdToIndex(idsToRender[instanceID]);
    VoronoiCell cell = cells[idOfCell];
    if (vertexID >= cell.vertexCount)
    {
        result = meshPositionOS;
        return;
    }
    result = meshPositionOS + vertices[cell.vertexStart + vertexID];
}

void GetVoxelNormal_float(float3 normal, uint instanceID, uint vertexID, out float3 result)
{
    uint idOfCell = voxelIdToIndex(idsToRender[instanceID]);
    VoronoiCell cell = cells[idOfCell];
    if (vertexID >= cell.vertexCount)
    {
        result = normal;
        return;
    }

    float3 v0, v1, v2;
    if (vertexID % 3 == 0)
    {
        v0 = vertices[cell.vertexStart + vertexID];
        v1 = vertices[cell.vertexStart + vertexID + 1];
        v2 = vertices[cell.vertexStart + vertexID + 2];
    }
    else if (vertexID % 3 == 1)
    {
        v0 = vertices[cell.vertexStart + vertexID - 1];
        v1 = vertices[cell.vertexStart + vertexID];
        v2 = vertices[cell.vertexStart + vertexID + 1];
    }
    else if (vertexID % 3 == 2)
    {
        v0 = vertices[cell.vertexStart + vertexID - 2];
        v1 = vertices[cell.vertexStart + vertexID - 1];
        v2 = vertices[cell.vertexStart + vertexID];
    }

    // Triangles are wound clockwise when viewed from outside the cell (Unity front face),
    // so cross(v1 - v0, v2 - v0) points outward.
    result = normalize(cross(v1 - v0, v2 - v0));
}

void GetColor_float(uint instanceID, out float4 color)
{
    uint3 idOfCell = idsToRender[instanceID].id;
    color = colors.Load(int4(idOfCell, 0));
}

#endif
