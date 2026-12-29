# sr-cyrl.pl -- sr-Latn.lang -> sr-Cyrl.lang by transliteration (shared rule: Serbian Cyrillic is
# not translated but converted from the Latin file; correct sr-Latn.lang and run this again).
# Names, units and placeholders stay in Latin, as Serbian orthography allows.
# Usage: perl ds9/tools/sr-cyrl.pl ds9/settings/jezici/sr-Latn.lang ds9/settings/jezici/sr-Cyrl.lang
#        perl ds9/tools/sr-cyrl.pl ds9/help/help-sr-Latn.html ds9/help/help-sr-Cyrl.html (also whatsnew-)
use strict;
use warnings;
use utf8;

my ($in, $out) = @ARGV;
open my $fi, '<:encoding(UTF-8)', $in or die "$in: $!";
open my $fo, '>:encoding(UTF-8)', $out or die "$out: $!";

my @protect = ('eSpeak DS9', 'eSpeak', 'MP3', 'WAV', 'Hz', 'ms', 'GNU GPL', 'Nemoguća vizija', 'Claude (Anthropic)', 'Anthropic', 'Claude',
    'Jonathan Duddington', 'Received Pronunciation', 'West Midlands', 'Hue', 'Saigon', 'Lingua Franca Nova', 'Lojban', 'Bypass', 'Formant',
    'Ctrl', 'Alt', 'F1', '{0}', '1.48.04',
    # help and What's New (HTML)
    'Espeak DS9', 'Espeak NG', 'Espeak', 'Speak', 'Reece H. Dunn', 'GitHub', 'Microsoft', 'MS Windows', 'Windows', 'SAPI 5X 64', 'SAPI 5X', 'SAPI 5',
    'SAPI', 'Speech API', 'JAWS for Windows', 'JAWS', 'NVDA', 'CLDR', 'Unicode', 'Unicodea', 'PCM', 'wav', 'mp3', 'txt', 'docx', 'odt', 'rtf', 'html',
    'epub', 'kbps', 'MB', 'PC', 'Michael', 'Test', 'x²', 'H₂O', 'km/h', 'kg, km, V', 'v2.0.0', 'DS9', 'Star Trek',
    'Espeak DS9 by Nemoguća vizija', 'next generation');

my %map = (
    'Lj'=>'Љ','LJ'=>'Љ','lj'=>'љ','Nj'=>'Њ','NJ'=>'Њ','nj'=>'њ','Dž'=>'Џ','DŽ'=>'Џ','dž'=>'џ',
    'A'=>'А','B'=>'Б','V'=>'В','G'=>'Г','D'=>'Д','Đ'=>'Ђ','E'=>'Е','Ž'=>'Ж','Z'=>'З','I'=>'И','J'=>'Ј','K'=>'К','L'=>'Л','M'=>'М',
    'N'=>'Н','O'=>'О','P'=>'П','R'=>'Р','S'=>'С','T'=>'Т','Ć'=>'Ћ','U'=>'У','F'=>'Ф','H'=>'Х','C'=>'Ц','Č'=>'Ч','Š'=>'Ш',
    'a'=>'а','b'=>'б','v'=>'в','g'=>'г','d'=>'д','đ'=>'ђ','e'=>'е','ž'=>'ж','z'=>'з','i'=>'и','j'=>'ј','k'=>'к','l'=>'л','m'=>'м',
    'n'=>'н','o'=>'о','p'=>'п','r'=>'р','s'=>'с','t'=>'т','ć'=>'ћ','u'=>'у','f'=>'ф','h'=>'х','c'=>'ц','č'=>'ч','š'=>'ш');

sub cyr {
    my $s = shift;
    my @kept;
    # Only whole words: "ms" inside "asamski" became "асаmsки" (2026-12-29). Longer names may take a
    # case ending, which is then written Cyrillic after a hyphen (eSpeaka -> eSpeak-а).
    for my $p (sort { length($b) <=> length($a) } @protect) {
        if (length($p) >= 5) { $s =~ s/(?<!\p{L})\Q$p\E(?=(\p{L}?))/push(@kept, $p . ($1 ne '' ? '-' : '')); "\x{E000}" . $#kept . "\x{E001}"/ge; }
        else { $s =~ s/(?<!\p{L})\Q$p\E(?!\p{L})/push(@kept, $p); "\x{E000}" . $#kept . "\x{E001}"/ge; }
    }
    # an access key inside a digraph (N&j) stays with the letter it marks
    $s =~ s/(Lj|LJ|lj|Nj|NJ|nj|Dž|DŽ|dž|[A-Za-zĐđŽžĆćČčŠš])/exists $map{$1} ? $map{$1} : $1/ge;
    $s =~ s/\x{E000}(\d+)\x{E001}/$kept[$1]/g;
    return $s;
}

if ($in =~ /\.html$/) {
    # help and What's New: only the text between tags; tags, entities and the style stay as they are
    local $/;
    my $doc = <$fi>;
    $doc =~ s/lang="sr-Latn"/lang="sr-Cyrl"/;
    my @parts = split /(<style>.*?<\/style>|<[^>]+>|&\w+;)/s, $doc;
    print $fo join '', map { /^(<|&\w+;$)/ ? $_ : cyr($_) } @parts;
    close $fo;
    exit 0;
}

while (my $line = <$fi>) {
    if ($line =~ /^#culture=/) { print $fo "#culture=sr-Cyrl\n"; next; }
    if ($line =~ /^#/) { $line =~ s/Serbian \(Latin script[^)]*\)/Serbian (Cyrillic, transliterated from sr-Latn.lang)/; print $fo $line; next; }
    my $eq = index($line, '=');
    if ($eq < 0) { print $fo $line; next; }
    print $fo substr($line, 0, $eq + 1), cyr(substr($line, $eq + 1));
}
close $fo;
