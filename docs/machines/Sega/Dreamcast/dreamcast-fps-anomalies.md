# Anomalies de la campagne Dreamcast

Les FPS figurent dans le [relevé par jeu](dreamcast-fps-par-jeu.md). Cette page consigne les plantages, blocages, anomalies graphiques ou audio et incompatibilités constatés pendant la campagne.

## Sonic Adventure (Europe)

- Release, dynarec SH‑4 et ARM7, Vulkan sans OIT, présentation WPF, rendu synchrone. La préparation du savestate s’arrête après la capture du 900e appel, avant celle du 1 200e. Windows renvoie `0xC0000005` et la pile signale `Sh4AddressSpace.WriteStoreQueueMappedNative`. Aucun savestate jouable ni relevé FPS produit sur ce passage.

## Skies of Arcadia

- Disque 1, Release, dynarecs SH‑4 et ARM7, Vulkan sans OIT, présentation WPF, rendu synchrone. La préparation du savestate s’arrête après le point de contrôle 7 500 de la reprise, avant le point 7 800. Windows renvoie `0xC0000005` dans `PvrTextureCache.TexturePixelWriter.Write`, lors de `WriteTextureToVram` depuis `PvrVulkanTextureDrawer.EndRenderPass`. Aucun FPS retenu.
- La reprise du même état sous Direct3D 11 standard, avec les mêmes entrées, s’arrête dans la même fenêtre. Le code est encore `0xC0000005` et la pile passe cette fois par `PvrDx11Renderer.ReadRttRenderTarget`, puis par le même chemin `WriteTextureToVram`.
- Un état jouable a ensuite été créé en interpréteur SH‑4 sous OpenGL, sur le menu de commandes du premier combat. Cet état se charge en dynarec sous Vulkan et Direct3D 11 et permet de terminer les fenêtres mesurées. Les échecs de préparation restent consignés ci-dessus.

## Fréquence vidéo émulée

- Taxi 2, copie PAL de `taxi2-drive.state`. La fréquence reste à 50 Hz sur les 900 appels. Le chrono est déjà à zéro après 300 appels et l’écran Game Over apparaît avant le 600e. Les FPS de ce passage sont écartés. Sur la même copie, 50 appels de chauffe et dix fenêtres de 20 appels tiennent dans la course. Les captures montrent un chrono de 5 secondes au début et de 1 seconde à la fin. Cette fenêtre sert à tous les nouveaux relevés PAL de Taxi 2.

Mesure directe après chargement du savestate, en DebugOptimized, dynarec SH‑4, Vulkan sans OIT, WPF et rendu synchrone. Les savestates de **Shenmue** et **Skies of Arcadia** produisent un signal de **50,000 Hz**. Ceux de **Crazy Taxi**, **Grandia II**, **Mortal Kombat Gold**, **Sega Rally 2**, **Shenmue II**, **Sonic Adventure**, **Space Channel 5** et **Taxi 2** produisent un signal de **59,945 Hz**. Cette fréquence est celle de la console émulée. Les FPS des tableaux mesurent le débit du banc sans limiteur de cadence.















- Skies of Arcadia — Release interpreter, Direct3D11, GPU native, Synchrone. PAL 50 Hz — Échec (code -532462766). Unhandled exception. System.MissingFieldException: Field not found: 'Vortice.DXGI.AdapterDescription.VendorId'.    at Veldrid.D3D11.D3D11GraphicsDevice..ctor(D3D11DeviceOptions options, Nullable`1 swapchainDesc)

- Sonic Adventure — Release interpreter, Direct3D11, GPU native, Synchrone. PAL 50 Hz — Échec (code -532462766). Unhandled exception. System.MissingFieldException: Field not found: 'Vortice.DXGI.AdapterDescription.VendorId'.    at Veldrid.D3D11.D3D11GraphicsDevice..ctor(D3D11DeviceOptions options, Nullable`1 swapchainDesc)

- Shenmue v1.001 — Release interpreter, Direct3D11, GPU native, Synchrone. PAL 50 Hz — Échec (code -532462766). Unhandled exception. System.MissingFieldException: Field not found: 'Vortice.DXGI.AdapterDescription.VendorId'.    at Veldrid.D3D11.D3D11GraphicsDevice..ctor(D3D11DeviceOptions options, Nullable`1 swapchainDesc)

- Shenmue II — Release interpreter, Direct3D11, GPU native, Synchrone. PAL 50 Hz — Échec (code -532462766). Unhandled exception. System.MissingFieldException: Field not found: 'Vortice.DXGI.AdapterDescription.VendorId'.    at Veldrid.D3D11.D3D11GraphicsDevice..ctor(D3D11DeviceOptions options, Nullable`1 swapchainDesc)

- Crazy Taxi — Release interpreter, Direct3D11, GPU native, Synchrone. PAL 50 Hz — Échec (code -532462766). Unhandled exception. System.MissingFieldException: Field not found: 'Vortice.DXGI.AdapterDescription.VendorId'.    at Veldrid.D3D11.D3D11GraphicsDevice..ctor(D3D11DeviceOptions options, Nullable`1 swapchainDesc)

- Grandia II — Release interpreter, Direct3D11, GPU native, Synchrone. PAL 50 Hz — Échec (code -532462766). Unhandled exception. System.MissingFieldException: Field not found: 'Vortice.DXGI.AdapterDescription.VendorId'.    at Veldrid.D3D11.D3D11GraphicsDevice..ctor(D3D11DeviceOptions options, Nullable`1 swapchainDesc)

- Mortal Kombat Gold — Release interpreter, Direct3D11, GPU native, Synchrone. PAL 50 Hz — Échec (code -532462766). Unhandled exception. System.MissingFieldException: Field not found: 'Vortice.DXGI.AdapterDescription.VendorId'.    at Veldrid.D3D11.D3D11GraphicsDevice..ctor(D3D11DeviceOptions options, Nullable`1 swapchainDesc)

- Sega Rally 2 — Release interpreter, Direct3D11, GPU native, Synchrone. PAL 50 Hz — Échec (code -532462766). Unhandled exception. System.MissingFieldException: Field not found: 'Vortice.DXGI.AdapterDescription.VendorId'.    at Veldrid.D3D11.D3D11GraphicsDevice..ctor(D3D11DeviceOptions options, Nullable`1 swapchainDesc)

- Space Channel 5 — Release interpreter, Direct3D11, GPU native, Synchrone. PAL 50 Hz — Échec (code -532462766). Unhandled exception. System.MissingFieldException: Field not found: 'Vortice.DXGI.AdapterDescription.VendorId'.    at Veldrid.D3D11.D3D11GraphicsDevice..ctor(D3D11DeviceOptions options, Nullable`1 swapchainDesc)

- Taxi 2 — Release interpreter, Direct3D11, GPU native, Synchrone. PAL 50 Hz — Échec (code -532462766). Unhandled exception. System.MissingFieldException: Field not found: 'Vortice.DXGI.AdapterDescription.VendorId'.    at Veldrid.D3D11.D3D11GraphicsDevice..ctor(D3D11DeviceOptions options, Nullable`1 swapchainDesc)

## Relevé rapide des modes les plus lents

Le premier passage OpenGL en présentation GPU native s’est bloqué sur une exception `EntryPointNotFoundException: glActiveTexture`. Dans le banc, la création de la fenêtre WPF détachait le contexte WGL initialisé par SegaEmu. Le banc crée désormais la fenêtre avant le producteur OpenGL. Les 24 modes OpenGL natifs ont alors chacun présenté 60 images GPU à une fréquence émulée de 50 Hz.
