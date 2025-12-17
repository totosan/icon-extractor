"""Core extraction logic for mxlibrary XML files."""

import base64
import html
import json
import re
import urllib.parse
from glob import glob
from pathlib import Path
from typing import Iterator


def sanitize_filename(name: str) -> str:
    """Sanitize a string for use as a filename.
    
    Replaces or removes characters that are invalid in filenames.
    """
    # Replace problematic characters with safe alternatives
    replacements = {
        "/": "-",
        "\\": "-",
        ":": "-",
        "*": "",
        "?": "",
        '"': "",
        "<": "",
        ">": "",
        "|": "",
    }
    for char, replacement in replacements.items():
        name = name.replace(char, replacement)
    
    # Remove leading/trailing whitespace and dots
    name = name.strip().strip(".")
    
    # Limit length (keep reasonable for most filesystems)
    if len(name) > 200:
        name = name[:200]
    
    return name


def extract_base64_svg(xml_content: str) -> str | None:
    """Extract base64-encoded SVG from mxGraphModel XML content.
    
    Args:
        xml_content: HTML-encoded mxGraphModel XML string
        
    Returns:
        Decoded SVG content or None if not found
    """
    # HTML-decode the XML content
    decoded_xml = html.unescape(xml_content)
    
    # Find the image data URI in the style attribute
    # Pattern: image=data:image/svg+xml,{base64_data}
    pattern = r'image=data:image/svg\+xml,([A-Za-z0-9+/=%]+)'
    match = re.search(pattern, decoded_xml)
    
    if not match:
        return None
    
    base64_data = match.group(1)
    
    # URL-decode if needed (some data might be URL-encoded)
    base64_data = urllib.parse.unquote(base64_data)
    
    # Add padding if necessary
    padding_needed = len(base64_data) % 4
    if padding_needed:
        base64_data += "=" * (4 - padding_needed)
    
    try:
        svg_bytes = base64.b64decode(base64_data)
        return svg_bytes.decode("utf-8")
    except Exception:
        return None


def parse_mxlibrary(file_path: Path) -> Iterator[tuple[str, str]]:
    """Parse an mxlibrary XML file and yield icon data.
    
    Args:
        file_path: Path to the mxlibrary XML file
        
    Yields:
        Tuples of (title, svg_content)
    """
    content = file_path.read_text(encoding="utf-8")
    
    # Extract JSON array from <mxlibrary> tags
    pattern = r"<mxlibrary>\s*(\[.*?\])\s*</mxlibrary>"
    match = re.search(pattern, content, re.DOTALL)
    
    if not match:
        raise ValueError(f"No valid mxlibrary content found in {file_path}")
    
    json_content = match.group(1)
    
    try:
        icons = json.loads(json_content)
    except json.JSONDecodeError as e:
        raise ValueError(f"Invalid JSON in {file_path}: {e}") from e
    
    for icon in icons:
        title = icon.get("title", "untitled")
        xml_content = icon.get("xml", "")
        
        svg_content = extract_base64_svg(xml_content)
        if svg_content:
            yield title, svg_content


def process_files(
    input_patterns: list[str],
    output_dir: Path,
    verbose: bool = False,
) -> None:
    """Process multiple XML files and extract icons.
    
    Args:
        input_patterns: List of file paths or glob patterns
        output_dir: Base output directory
        verbose: Enable verbose logging
    """
    # Collect all files from patterns
    files: list[Path] = []
    for pattern in input_patterns:
        # Try as glob pattern first
        matched = glob(pattern, recursive=True)
        if matched:
            files.extend(Path(f) for f in matched)
        else:
            # Treat as literal path
            path = Path(pattern)
            if path.exists():
                files.append(path)
            else:
                print(f"Warning: No files matched '{pattern}'")
    
    if not files:
        print("No input files found.")
        return
    
    # Track filenames for auto-rename with index
    filename_counts: dict[str, int] = {}
    
    for file_path in files:
        if verbose:
            print(f"Processing: {file_path.name}")
        
        # Create output directory named from filename (without extension)
        file_output_dir = output_dir / sanitize_filename(file_path.stem)
        file_output_dir.mkdir(parents=True, exist_ok=True)
        
        extracted_count = 0
        skipped_count = 0
        
        try:
            for title, svg_content in parse_mxlibrary(file_path):
                safe_title = sanitize_filename(title)
                output_filename = f"{safe_title}.svg"
                output_path = file_output_dir / output_filename
                
                # Skip if file already exists (each icon has unique ID in title)
                if output_path.exists():
                    skipped_count += 1
                    if verbose:
                        print(f"  Skipped (exists): {output_filename}")
                    continue
                output_path.write_text(svg_content, encoding="utf-8")
                
                extracted_count += 1
                if verbose:
                    print(f"  Extracted: {output_filename}")
            
            status = f"✓ {file_path.name}: {extracted_count} icons → {file_output_dir}"
            if skipped_count:
                status += f" ({skipped_count} skipped)"
            print(status)
            
        except Exception as e:
            print(f"✗ {file_path.name}: {e}")
