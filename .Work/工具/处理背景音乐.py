"""从官方包的六首 WAV 直接生成游戏用 Vorbis，输出到指定的暂存目录。"""

import argparse
from pathlib import Path
import subprocess


# 文件名、原曲名、保留区间（秒）、固定增益（dB）、尾部淡出（秒）。
# 原曲开头留少量余量保护起音。8-bit 结尾仍有信号，需单独收尾。
TRACKS = [
    ("bgm_Mainmenu_01", "Theme of VPet Simulator", 0.960, 97.40, 0.0, 0.50),
    ("bgm_Mainmenu_02", "风格3", 1.420, 113.95, 6.1, 0.50),
    ("bgm_Mainmenu_03", "TravelVPet", 0.965, 95.15, 7.2, 0.70),
    ("bgm_Camp", "主题5_", 0.965, 98.00, 7.0, 0.85),
    ("bgm_Tutorial", "Theme of VUPSimulator 8-bit", 1.355, 106.89, -8.2, 0.45),
    ("bgm_Shop", "Sbeam Purchasing", 0.960, 97.85, -5.5, 0.45),
]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path, help="原始 WAV 所在目录")
    parser.add_argument("output", type=Path, help="空的输出目录")
    parser.add_argument("--ffmpeg", default="ffmpeg")
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    for name, title, start, end, gain, fade in TRACKS:
        filters = (
            f"atrim=start={start}:end={end},asetpts=PTS-STARTPTS,volume={gain}dB,"
            f"afade=t=in:d=0.035,afade=t=out:st={end-start-fade:.3f}:d={fade}:curve=hsin"
        )
        # 只保留署名和曲名，去掉工作站路径等制作信息。
        tags = ["-metadata", f"title={title}", "-metadata", "source=虚拟桌宠模拟器"]
        if name == "bgm_Shop":
            tags += ["-metadata", "artist=MoWan", "-metadata", "copyright=LBGame"]
        subprocess.run([
            args.ffmpeg, "-loglevel", "error", "-nostdin", "-n",
            "-i", args.source / f"{title}.wav", "-map", "0:a:0", "-map_metadata", "-1",
            "-af", filters, "-c:a", "libvorbis", "-q:a", "6", *tags, args.output / f"{name}.ogg",
        ], check=True)


if __name__ == "__main__":
    main()
