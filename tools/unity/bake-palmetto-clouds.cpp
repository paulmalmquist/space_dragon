// Offline utility. From the x64 VS tools prompt:
// cl /nologo /O2 /openmp bake-palmetto-clouds.cpp
// bake-palmetto-clouds.exe 4096
// ffmpeg -y -f rawvideo -pixel_format rgb24 -video_size 4096x1024 -i clouds.rgb -frames:v 1 PalmettoClouds.png
// Place this linear data texture in TownDrive/Runtime/Resources. R = integrated
// opacity, G = premultiplied light, B = thin high cloud. Azimuth zero faces +Z.
#include <algorithm>
#include <cmath>
#include <cstdio>
#include <cstdlib>
#include <vector>

static float grid[128 * 128 * 128];
static float saturate(float x) { return std::min(1.f, std::max(0.f,x)); }
static float lerp(float a, float b, float t) { return a + (b-a)*t; }
static float ease(float t) { return t*t*(3-2*t); }
static float sample(int x, int y, int z) { return grid[((z&127)*128 + (y&127))*128 + (x&127)]; }
static float noise(float x, float y, float z) {
    int i = int(floorf(x)), j = int(floorf(y)), k = int(floorf(z));
    float u = ease(x-i), v = ease(y-j), w = ease(z-k);
    auto plane = [&](int h) {
        return lerp(lerp(sample(i,j,h),sample(i+1,j,h),u),
                    lerp(sample(i,j+1,h),sample(i+1,j+1,h),u),v);
    };
    return lerp(plane(k),plane(k+1),w);
}

// Broad banks with a common lifting condensation level and variable tops.
// Coordinates measured in units of cloud base height above the camera.
static float density(float x, float y, float z, bool detail) {
    const float h = y-1;
    if (h<0 || h>.78f) return 0;
    x -= .29f*h;
    float mass = .31f*noise(x*1.16f,4,z*1.16f) + .49f*noise(x*2.35f,1.3f*y,z*2.35f);
    float cutoff = .522f + .31f*h + .15f*h*h + .17f*saturate(1-13*h);
    if (mass < cutoff-.205f) return 0;
    float base = mass + .152f*noise(x*5.2f,y*5.5f,z*5.2f)
                      + .089f*noise(x*11.3f,y*12.9f,z*11.3f);
    if (base < cutoff-.08f) return 0;
    float erosion = detail ? .056f*noise(x*23.2f,y*25,z*23.2f)
                           + .032f*noise(x*48,y*49,z*48)
                           + .019f*noise(x*93,y*97,z*93)
                           + .012f*noise(x*199,y*190,z*199) : .059f;
    return saturate((base + erosion - cutoff - .082f)*12) * saturate(35*h);
}

int main(int argc, char** argv) {
    int width = argc > 1 ? atoi(argv[1]) : 4096, height = width/4;
    if (width < 16 || width > 8192 || width%4 != 0) return 3;
    unsigned seed = 739;
    for (auto& f : grid) {
        seed = seed*1664525U + 1013904223U;
        f = float(seed >> 8)/16777216;
    }
    std::vector<unsigned char> pixels(width*height*3);
    #pragma omp parallel for schedule(dynamic, 1) num_threads(6)
    for (int row=0; row<height; row++) {
        float elevation = (1-(row+.5f)/height)*1.57079633f;
        for(int col=0; col<width; col++) {
            float angle = (col+.5f)/width*6.2831853f;
            float dx = sinf(angle)*cosf(elevation), dy = sinf(elevation), dz = cosf(angle)*cosf(elevation);
            float light=0, transmission=1;
            float stepSize = width>=3000 ? .012f : .021f;
            if (dy>.038f) {
                for(float t=1/dy; t<16 && t*dy<1.78f && transmission>.008f; t+=stepSize) {
                    float x=dx*t, y=dy*t, z=dz*t;
                    float d=density(x,y,z,true);
                    if (d<=0) continue;
                    float opticalDepth=0;
                    // Trace to the same sun direction as TownDriveLighting.
                    for(float s=.017f; s<.73f && y+.786f*s<1.78f; s*=1.94f)
                        opticalDepth+=density(x+.509f*s,y+.786f*s,z+.351f*s,false)*s;
                    float radiance=.155f + .27f*(y-1) + .77f*expf(-12*opticalDepth);
                    float absorption = 1-expf(-d*stepSize*29);
                    light += transmission * absorption * radiance;
                    transmission *= 1-absorption;
                }
            }
            float u = dx/(dy+.1f), v = dz/(dy+.1f);
            v += noise(u*.65f,3,v*.8f)*.3f;
            float cirrus = .54f*noise(u*.82f,2,v*2.1f) + .25f*noise(u*1.8f,2,v*6)
                         + .14f*noise(u*4,4,v*18) + .07f*noise(u*9,7,v*45);
            unsigned char* out = &pixels[(row*width+col)*3];
            out[0] = (unsigned char)(255*saturate(1-transmission)+.5f);
            out[1] = (unsigned char)(255*saturate(light)+.5f);
            out[2] = (unsigned char)(255*saturate((cirrus-.475f)*2.9f)+.5f);
        }
    }
    FILE* f = nullptr;
    if (fopen_s(&f,"clouds.rgb","wb") || !f) return 1;
    auto written = fwrite(pixels.data(),1,pixels.size(),f);
    fclose(f);
    return written == pixels.size() ? 0 : 2;
}
