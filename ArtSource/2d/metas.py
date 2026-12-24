#!/usr/bin/env python3
"""Import settings for the pictures outside Resources/Icons and Resources/Splash (those two are set by
Assets/Scripts/Editor/ArtImport.cs): keep their size and their transparency. Guids are the ones Headless/make_meta.py gives."""
import hashlib
import os

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
TEXT = '''fileFormatVersion: 2
guid: {guid}
TextureImporter:
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: 1
  isReadable: 0
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  compressionQuality: 50
  spriteMode: 1
  spriteMeshType: 0
  spritePixelsToUnits: 100
  alphaUsage: 1
  alphaIsTransparency: 1
  textureType: 8
  textureShape: 1
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 2
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
  userData:
  assetBundleName:
  assetBundleVariant:
'''
for folder in ('Resources/Logo', 'AppIcon'):
    d = os.path.join(ROOT, 'Assets', folder)
    for f in sorted(os.listdir(d) if os.path.isdir(d) else []):
        if f.endswith('.png'): open(os.path.join(d, f + '.meta'), 'w').write(TEXT.format(guid=hashlib.md5(f'gemtd:{folder}/{f}'.encode()).hexdigest())); print(folder + '/' + f)
