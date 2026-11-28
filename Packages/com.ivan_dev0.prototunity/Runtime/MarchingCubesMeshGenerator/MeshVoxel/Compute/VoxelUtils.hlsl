#ifndef VOXEL_UTILS
#define VOXEL_UTILS

#include "TexturePointTypes.hlsl"

struct Voxel
{
    uint3 id;
};

Texture3D<float> points;
uint3 numPointsPerAxis;

Texture3D<int> types;
int typeToRender;

float3 voxelPositionWS(Voxel voxel)
{
    return voxel.id - ((numPointsPerAxis - 1.0) * 0.5f);
}

uint voxelIdToIndex(Voxel voxel)
{
    return voxel.id.x + voxel.id.y * numPointsPerAxis.x + voxel.id.z * numPointsPerAxis.x * numPointsPerAxis.y;
}

int getVoxelType(Voxel voxel)
{
    return types[voxel.id];
}

float getVoxelScale(uint3 coord)
{
    // A WATER voxel has the scale of its amount of water. A voxel of other types has the scale 1.
    return types[coord] == WATER ? clamp(points[coord], 0, 1) : 1;
}

#endif
