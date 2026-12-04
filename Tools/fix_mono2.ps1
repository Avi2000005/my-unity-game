$file = 'c:\Users\chate\Desktop\Echos_of_Forgotten_Painter\Assets\Painterly\Scripts\MonoCompanion.cs'
$lines = [System.IO.File]::ReadAllLines($file)

# Find the start and end lines of FindInLevel method (lines 249-270, 0-indexed = 248-269)
# We will replace lines 249..270 (1-indexed)
$startIdx = 248  # 0-based index of line 249
$endIdx   = 269  # 0-based index of line 270

$newMethod = @(
    '    	public static MonoCompanion FindInLevel()',
    '    	{',
    '    		// FindAnyObjectByType with Include finds DISABLED GameObjects too.',
    '    		// Mono starts inactive (disabled) until the sleeping tree is painted.',
    '    		// GameObject.Find() CANNOT find disabled/inactive objects,',
    '    		// so the original code returned null and Mono never appeared in Level 1.',
    '    		MonoCompanion direct = Object.FindAnyObjectByType<MonoCompanion>((FindObjectsInactive)1);',
    '    		if ((Object)(object)direct != (Object)null) return direct;',
    '    		return null;',
    '    	}'
)

$before = $lines[0..($startIdx - 1)]
$after  = $lines[($endIdx + 1)..($lines.Length - 1)]

$newLines = $before + $newMethod + $after

[System.IO.File]::WriteAllLines($file, $newLines, [System.Text.Encoding]::UTF8)
Write-Host "FindInLevel patched. Total lines: $($newLines.Length)"

# Verify
$verify = Get-Content $file -Raw
if ($verify -match 'FindAnyObjectByType.*MonoCompanion') { Write-Host "FIND FIX VERIFIED OK" } else { Write-Host "FIND FIX FAILED - check manually" }
