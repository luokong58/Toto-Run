"""Compatibility entry point for the single release packer."""
import runpy
from pathlib import Path

if __name__ == '__main__':
    runpy.run_path(str(Path(__file__).resolve().parents[1]/'Art/archive.py'), run_name='__main__')
