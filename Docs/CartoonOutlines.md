# Cartoon model outlines

Black silhouette and corner outlines are enabled on the PC and Mobile URP renderers. The models keep their existing materials, textures and lighting. The effect runs before transparent character sprites and UI, preserving their drawn appearance.

Select **Assets / Olaf Stuff / Rendering / Cartoon Outlines** to adjust the material:

| Setting | Default | Effect |
| --- | --- | --- |
| Outline Colour | Black | Ink colour and opacity |
| Outline Width | 2.5 | Width in pixels at 1080p, scaled with resolution; zero disables lines |
| Full Width Distance | 5 | Camera-space distance at which lines retain their full nearby width |
| Distance Falloff | 1 | Controls thinning with distance; larger values thin faster, zero restores constant width |
| Depth Edge Threshold | 0.02 | Lower values detect smaller depth discontinuities |
| Corner Edge Threshold | 0.35 | Lower values outline shallower changes in surface direction |

The **Cartoon Model Outlines** renderer feature can also be toggled on either **Assets/Settings/PC_Renderer** or **Mobile_Renderer**. Existing renderer features, including PC ambient occlusion, are retained.

`CartoonModelOutlines.shader` uses camera depth and normals to detect geometry contours and hard corners, then blends ink over the existing opaque colour. It uses URP 17.6's built-in Full Screen Pass feature with Render Graph support, requests Depth/Normal inputs, and avoids a colour-buffer copy. No new packages or runtime C# components are required.

The effect follows opaque geometry rather than texture patterns. Coplanar surfaces with matching normals may have no detectable boundary. Transparent sprites and UI are rendered afterward.

Line width now falls with camera depth beyond Full Width Distance. With the defaults, objects at 10 units receive half the nearby width, and at 20 units one quarter. Subpixel lines also receive reduced opacity, keeping tiny distant details from filling with solid black. Nearby width, colours and edge thresholds remain unchanged.

Distance-falloff validation: compared the same runtime viewpoint with falloff zero and one. The distant rocking toy retained its coloured parts with falloff enabled, and far chairs had thinner edges while the nearby geometry remained outlined. Shader compilation and current Console error checks passed. Temporary runtime camera/player positions were discarded when leaving Play Mode.

Validation: visually compared the current daycare with width zero and 2.5; inspected outlines on chairs, tables, shelves, windows, walls and the ball, with character artwork and textured surfaces preserved. The shader compiled and was supported on the Editor's Direct3D11 device. Both the PC deferred and Mobile forward renderer configurations ran without shader errors; the original PC quality configuration was restored. Renderer feature references and default material settings were checked after Play Mode. Current Console error checks were clean. An attempted direct pixel-difference capture was unavailable outside end-of-frame; visual comparisons used the Game-view capture tool instead. No standalone build or physical mobile-device test was run.
