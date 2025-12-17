"""Command-line interface for icon-extractor."""

import argparse
import sys
from pathlib import Path

from .extractor import process_files


def main() -> int:
    """Main entry point for the CLI."""
    parser = argparse.ArgumentParser(
        prog="icon-extractor",
        description="Extract SVG images from draw.io mxlibrary XML files.",
    )
    parser.add_argument(
        "input",
        nargs="+",
        help="Input XML file(s) or glob pattern(s) to process",
    )
    parser.add_argument(
        "-o",
        "--output",
        type=Path,
        default=Path.cwd(),
        help="Output directory (default: current directory)",
    )
    parser.add_argument(
        "-v",
        "--verbose",
        action="store_true",
        help="Enable verbose output",
    )

    args = parser.parse_args()

    try:
        process_files(args.input, args.output, verbose=args.verbose)
        return 0
    except Exception as e:
        print(f"Error: {e}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
