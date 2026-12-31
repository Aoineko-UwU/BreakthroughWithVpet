"""从本地 Unity 资源包恢复暮色营地所用的六个插件，默认只检查。"""
import argparse
import gzip
import hashlib
import io
import json
import re
import tarfile
import tempfile
from pathlib import Path

# 只接受核对过的包内容，避免同名归档夹带其他插件或覆盖 Packages 清单。
PACKAGES = {
    "Assets/Plugins/Graphy": ("Graphy 3.0.5 (Assets导入版)", "5a6e84ba45517796bafbde4aadf54a673cb4ef2c43b3b1836a4d388cab72c0ff"),
    "Assets/Plugins/EditorAttributes": ("EditorAttributes 2.9.2 (Assets导入版)", "18f0bc01f8dac2abacc202231f65c0357d5ce1b2eaddf4bc702aa8798df1fe62"),
    "Assets/AssetKits": ("UI Particle Image 1.2.2", "1926a2ddc76299035c2b3734cfb0aed5a1af08fc22492e0c17fe575ff560eeba"),
    "Assets/Plugins/Febucci": ("Text Animator for Unity v2.3.0", "5ea3239c9d8d1da1b10030fe7282c9417b2ccba179511c33477fcfee621065dd"),
    "Assets/Plugins/Sirenix": ("Odin Inspector and Serializer 3.3.1.12", "fcb93193b6dca3f48b79b091a83a8acd0d02ca4fe67618bc1965f3781032a74f"),
    "Assets/Shapes": ("Shapes v4.1.3", "e136b6a389513e9af35be3e41565245197cc466084e9aa97aea0256910720569"),
}
SKIP = {"Demo", "Demos", "Samples", "Example", "Extra", "Integrations", "OdinUpgrader.cs"}
MARKERS = {
    "Graphy": "Runtime/Tayx.Graphy.asmdef",
    "EditorAttributes": "Runtime/Scripts/EditorAttributes.asmdef",
    "AssetKits": "ParticleImage/Runtime/ParticleImage.asmdef",
    "Febucci": "Text Animator/Scripts/Runtime/Febucci.TextAnimator.Runtime.asmdef",
    "Sirenix": "Assemblies/Sirenix.OdinInspector.Editor.dll",
    "Shapes": "Scripts/Runtime/Shapes Runtime.asmdef",
}


def adapt(name, data):
    """按本工程的输入、构建与渲染方式调整第三方配置。"""
    if name.endswith("Tayx.Graphy.asmdef"):
        config = json.loads(data)
        config["references"] = []
        config["defineConstraints"] = ["UNITY_EDITOR || DEVELOPMENT_BUILD"]
        config["versionDefines"] = [d for d in config["versionDefines"] if d["name"] != "com.unity.inputsystem"]
        return json.dumps(config, indent=4).encode()
    if name.startswith("Assets/Shapes/") and name.endswith(".asmdef"):
        config = json.loads(data)
        config["references"] = [r for r in config["references"] if "HighDefinition" not in r]
        config["versionDefines"] = [{"name": "com.unity.render-pipelines.universal",
                                     "expression": "14.0.0", "define": "SHAPES_URP"}]
        return json.dumps(config, indent=4).encode()
    if name.endswith("Shapes Config.asset"):
        return data.replace(b"autoConfigureRenderPipeline: 1", b"autoConfigureRenderPipeline: 0")
    if name.endswith("Shapes UI Assets.asset"):
        return data.split(b"  sampleMaterials:")[0] + b"  sampleMaterials: []\n"
    return data


def unpack(archive, root, stage):
    """仅复制选定目录的原始文件和配套 meta，不采用归档中的路径直接解压。"""
    with tarfile.open(fileobj=io.BytesIO(gzip.decompress(archive)), mode="r:") as package:
        members = {m.name.removeprefix("./"): m for m in package if m.isfile()}
        for key, info in members.items():
            if not key.endswith("/pathname"):
                continue
            name = package.extractfile(info).read().decode("utf-8-sig").splitlines()[0]
            if name != root and not name.startswith(root + "/"):
                continue
            if SKIP.intersection(Path(name).parts):
                continue
            target = stage / name
            if not target.resolve().is_relative_to(stage / root):
                raise ValueError(name)
            target.parent.mkdir(parents=True, exist_ok=True)
            guid = key.split("/")[0]
            meta = package.extractfile(members[guid + "/asset.meta"]).read()
            if b"guid: " + guid.encode() not in meta:
                raise ValueError(f"GUID 不匹配 {name}")
            Path(str(target) + ".meta").write_bytes(meta)
            asset = members.get(guid + "/asset")
            if asset:
                target.write_bytes(adapt(name, package.extractfile(asset).read()))
            else:
                target.mkdir(exist_ok=True)

    # 个别包没有导出最外层目录。补充稳定标识，不覆盖工程已有的 Plugins.meta。
    folder = stage / root
    if not folder.is_dir():
        raise ValueError(root)
    meta = Path(str(folder) + ".meta")
    if not meta.exists():
        guid = hashlib.sha256(("Camp/" + root).encode()).hexdigest()[:32]
        meta.write_text(f"fileFormatVersion: 2\nguid: {guid}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n", encoding="utf-8")


def check_guids(stage):
    """部署前一次性检查项目与所有待装插件的 GUID。"""
    guids = {}
    for base in [Path("Assets"), stage]:
        for meta in base.rglob("*.meta"):
            with meta.open("rb") as handle:
                match = re.search(rb"^guid: ([0-9a-f]{32})", handle.read(512), re.M)
            if not match:
                continue
            guid = match[1]
            if guid in guids and meta.is_relative_to(stage):
                raise ValueError(f"重复 GUID {meta} / {guids[guid]}")
            guids[guid] = meta


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path, help="本地 Unity 资源包目录")
    parser.add_argument("--install", action="store_true", help="从项目根目录执行，仅安装尚不存在的插件目录")
    args = parser.parse_args()
    if not Path("Assets/Script/Core/GameProgress.cs").is_file() or not Path("Assets/Plugins.meta").is_file():
        parser.error("请在暮色营地项目根目录运行")
    if not args.source.is_dir():
        parser.error("资源包目录不存在")
    cache = Path(".codex-work")
    cache.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=cache) as tmp:
        stage = Path(tmp).resolve()
        pending = []
        for root, (name, digest) in PACKAGES.items():
            if Path(root).exists() or Path(root + ".meta").exists():
                if not (Path(root) / MARKERS[Path(root).name]).is_file() or not Path(root + ".meta").is_file():
                    parser.error(f"目录已有其他内容或安装不完整，请先核对 {root} 和配套 meta")
                print("已存在，保留原内容", root)
                continue
            matches = list(args.source.rglob(name + ".unitypackage"))
            archive = matches[0].read_bytes() if len(matches) == 1 else b""
            if hashlib.sha256(archive).hexdigest() != digest:
                parser.error(f"未找到唯一且内容一致的包 {name}")
            unpack(archive, root, stage)
            pending.append(root)
            print("已核对", name)
        check_guids(stage)
        if not args.install:
            print("待安装", len(pending), "项，检查模式未写入 Assets")
            return
        tool = Path("Assets/Plugins/CampPluginSetup/Editor/CampPluginSetup.cs")
        code = Path(__file__).with_name(tool.name).read_bytes()
        if tool.exists() and tool.read_bytes().replace(b"\r\n", b"\n") != code.replace(b"\r\n", b"\n"):
            parser.error(f"已有不同的插件初始化脚本，请先核对 {tool}")
        for root in pending:
            Path(root).parent.mkdir(parents=True, exist_ok=True)
            for suffix in [".meta", ""]:
                (stage / (root + suffix)).rename(root + suffix)
        if not tool.exists():
            tool.parent.mkdir(parents=True, exist_ok=True)
            tool.write_bytes(code)
        print("已安装", len(pending), "项。请按插件接入文档完成编辑器初始化。")


if __name__ == "__main__":
    main()
