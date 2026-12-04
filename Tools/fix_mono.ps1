$file = 'c:\Users\chate\Desktop\Echos_of_Forgotten_Painter\Assets\Painterly\Scripts\MonoCompanion.cs'
$content = Get-Content $file -Raw -Encoding UTF8

# Fix 1: Change the _lineUntil in PlayWakeLine from 14f to 999f
# Wake dialogue lines should NEVER auto-expire - player presses Space/E to advance
$content = $content -replace '_lineUntil = Time\.time \+ 14f;', '_lineUntil = Time.time + 999f; // wake dialogue never auto-expires'

# Fix 2: Replace FindInLevel to use FindAnyObjectByType (finds disabled GameObjects)
# The old code used GameObject.Find which cannot find disabled/inactive objects
$oldLines = @'
    	public static MonoCompanion FindInLevel()
    	{
    		GameObject val = GameObject.Find("Mono");
'@

$newLines = @'
    	public static MonoCompanion FindInLevel()
    	{
    		// FindAnyObjectByType with Include finds DISABLED GameObjects too.
    		// Mono starts inactive (disabled) until the sleeping tree is painted.
    		// GameObject.Find() cannot find disabled objects, so this was returning null.
    		MonoCompanion direct = Object.FindAnyObjectByType<MonoCompanion>((FindObjectsInactive)1);
    		if ((Object)(object)direct != (Object)null) return direct;
    		GameObject val = GameObject.Find("Mono_NEVER_USED");
'@

$content = $content.Replace($oldLines, $newLines)

[System.IO.File]::WriteAllText($file, $content, [System.Text.Encoding]::UTF8)
Write-Host "Done. Lines changed."

# Verify
$check = Get-Content $file -Raw
if ($check -match '999f') { Write-Host "LINE FIX OK" } else { Write-Host "LINE FIX FAILED" }
if ($check -match 'FindAnyObjectByType') { Write-Host "FIND FIX OK" } else { Write-Host "FIND FIX FAILED" }
