const fs = require('fs');
const path = require('path');

const srcDir = 'C:\\Users\\chate\\Documents\\painter_game_assests\\audio';
const destDir = path.resolve(__dirname, '..', 'Assets', 'Resources', 'Audio', 'Voices');

if (!fs.existsSync(destDir)) {
    fs.mkdirSync(destDir, { recursive: true });
}

const mapping = [
    { prefix: 'Light! I am finally awake', target: 'mono_wake_01.mp3' },
    { prefix: 'Ari, with your magic painter', target: 'mono_wake_02.mp3' },
    { prefix: 'Look towards the ancient stone wall ahead', target: 'mono_wake_03.mp3' },
    { prefix: 'Look toward the eastern wall', target: 'mono_look_eastern_wall.mp3' },
    { prefix: 'Watch out Ari! Ink Crawlers sent by the Color Thief', target: 'mono_crawler_ambush.mp3' },
    { prefix: 'You got the red fragment', target: 'mono_fragment_collected.mp3' },
    { prefix: 'The water has returned to the fountain', target: 'mono_fountain_restored.mp3' },
    { prefix: 'This forest was once full of life', target: 'mono_l2_intro.mp3' },
    { prefix: 'An Ink Crawler is approaching', target: 'mono_l2_ambush1_w1.mp3' },
    { prefix: 'Great hit, Ari! Another crawler', target: 'mono_l2_ambush1_w2.mp3' },
    { prefix: "That's two down! Here comes the last one", target: 'mono_l2_ambush1_w3.mp3' },
    { prefix: 'All three crawlers are defeated', target: 'mono_l2_ambush1_clear.mp3' },
    { prefix: 'Fragment 1 of 3! The forest remembers', target: 'mono_l2_frag1_collect.mp3' },
    { prefix: 'Look up at the ridge, Ari! A Smudge Bat', target: 'mono_l2_ambush2_w1.mp3' },
    { prefix: 'Direct hit! Another Smudge Bat', target: 'mono_l2_ambush2_w2.mp3' },
    { prefix: 'Only one Smudge Bat left', target: 'mono_l2_ambush2_w3.mp3' },
    { prefix: 'The ridge is clear! The Smudge Bats', target: 'mono_l2_ambush2_clear.mp3' },
    { prefix: 'Puzzle Piece 2 of 3 collected', target: 'mono_l2_frag2_collect.mp3' },
    { prefix: 'The Green Color is unlocked', target: 'mono_green_unlocked.mp3' },
    { prefix: 'Watch out Ari, enemies are close', target: 'mono_l3_enemy_warning.mp3' },
    { prefix: 'Look Ari, the vibrant color of the ocean', target: 'mono_l3_ocean_restored.mp3' }
];

const files = fs.readdirSync(srcDir);
console.log(`Found ${files.length} files in source directory.`);

for (const map of mapping) {
    const matched = files.find(f => f.toLowerCase().startsWith(map.prefix.toLowerCase()));
    if (matched) {
        const srcPath = path.join(srcDir, matched);
        const destPath = path.join(destDir, map.target);
        fs.copyFileSync(srcPath, destPath);
        console.log(`Copied [${map.target}] from "${matched}"`);
    } else {
        console.warn(`WARNING: No file matched prefix "${map.prefix}"`);
    }
}
