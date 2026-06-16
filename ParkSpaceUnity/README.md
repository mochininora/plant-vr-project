# Realistic Park Space Unity

Unity で編集するためのリアル寄り公園空間プロジェクトです。ゲームではなく、VR/3D 向けに歩ける公園を作るための土台です。

## 開き方

1. Unity Hub を開きます。
2. **Add project from disk** で `C:\Users\user\code\vr\ParkSpaceUnity` を選びます。
3. Unity `6000.1.0f1` で開きます。
4. 上部メニューの **Park Space > Build Realistic Park Scene** を押します。
5. `Assets/Scenes/RealisticPark.unity` が作成されます。

## できること

- 起伏のある地形、曲がった砂利道、石の広場、池、橋、岸辺の石、葦を生成します。
- 樹木、針葉樹、低木、草むら、野花、落ち葉をランダムに配置します。
- ベンチ、街灯、案内板、ゴミ箱など生活感のある小物を置きます。
- `Model Replacement Slots` に、あとから FBX/GLB などのリアルな3Dモデルを差し替えられます。
- `Main Camera - human eye path view` は、人の目線に近い確認用カメラです。

## 編集のコツ

- Unity の Hierarchy で `Realistic Park - editable environment` を開くと、用途ごとに整理されています。
- 手作りの仮モデルは雰囲気確認用です。リアルさを上げるなら、`Replace With ...` のスロットに高品質な木、遊具、カフェ、彫刻モデルを置いてください。
- VRで歩けるようにする場合は、あとから XR Interaction Toolkit を追加し、`Main Camera - human eye path view` の位置に XR Origin を置くと始めやすいです。
- 重くなったら、草むらや落ち葉のグループを非表示にすると軽く確認できます。

## メニュー

- **Park Space > Build Realistic Park Scene**: リアル寄りの公園を生成します。
- **Park Space > Build Park Scene**: 以前の軽量な仮公園を生成します。
