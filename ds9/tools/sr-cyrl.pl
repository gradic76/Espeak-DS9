# sr-cyrl.pl -- sr-Latn.lang -> sr-Cyrl.lang by transliteration (shared rule: Serbian Cyrillic is
# not translated but converted from the Latin file; correct sr-Latn.lang and run this again).
# Names, units and placeholders stay in Latin, as Serbian orthography allows.
# Usage: perl ds9/tools/sr-cyrl.pl ds9/settings/jezici/sr-Latn.lang ds9/settings/jezici/sr-Cyrl.lang
use strict;
use warnings;
use utf8;

my ($in, $out) = @ARGV;
open my $fi, '<:encoding(UTF-8)', $in or die "$in: $!";
open my $fo, '>:encoding(UTF-8)', $out or die "$out: $!";

my @protect = ('eSpeak DS9', 'eSpeak', 'MP3', 'WAV', 'Hz', 'ms', 'GNU GPL', 'Nemoguća vizija', 'Claude (Anthropic)', 'Anthropic', 'Claude',
    'Jonathan Duddington', 'Received Pronunciation', 'West Midlands', 'Hue', 'Saigon', 'Lingua Franca Nova', 'Lojban', 'Bypass', 'Formant',
    'Ctrl', 'Alt', 'F1', '{0}', '1.48.04');

my %map = (
    'Lj'=>'Љ','LJ'=>'Љ','lj'=>'љ','Nj'=>'Њ','NJ'=>'Њ','nj'=>'њ','Dž'=>'Џ','DŽ'=>'Џ','dž'=>'џ',
    'A'=>'А','B'=>'Б','V'=>'В','G'=>'Г','D'=>'Д','Đ'=>'Ђ','E'=>'Е','Ž'=>'Ж','Z'=>'З','I'=>'И','J'=>'Ј','K'=>'К','L'=>'Л','M'=>'М',
    'N'=>'Н','O'=>'О','P'=>'П','R'=>'Р','S'=>'С','T'=>'Т','Ć'=>'Ћ','U'=>'У','F'=>'Ф','H'=>'Х','C'=>'Ц','Č'=>'Ч','Š'=>'Ш',
    'a'=>'а','b'=>'б','v'=>'в','g'=>'г','d'=>'д','đ'=>'ђ','e'=>'е','ž'=>'ж','z'=>'з','i'=>'и','j'=>'ј','k'=>'к','l'=>'л','m'=>'м',
    'n'=>'н','o'=>'о','p'=>'п','r'=>'р','s'=>'с','t'=>'т','ć'=>'ћ','u'=>'у','f'=>'ф','h'=>'х','c'=>'ц','č'=>'ч','š'=>'ш');

sub cyr {
    my $s = shift;
    my @kept;
    for my $p (sort { length($b) <=> length($a) } @protect) {
        $s =~ s/\Q$p\E/push(@kept, $p); "\x{E000}" . $#kept . "\x{E001}"/ge;
    }
    # an access key inside a digraph (N&j) stays with the letter it marks
    $s =~ s/(Lj|LJ|lj|Nj|NJ|nj|Dž|DŽ|dž|[A-Za-zĐđŽžĆćČčŠš])/exists $map{$1} ? $map{$1} : $1/ge;
    $s =~ s/\x{E000}(\d+)\x{E001}/$kept[$1]/g;
    return $s;
}

while (my $line = <$fi>) {
    if ($line =~ /^#culture=/) { print $fo "#culture=sr-Cyrl\n"; next; }
    if ($line =~ /^#/) { $line =~ s/Serbian \(Latin script[^)]*\)/Serbian (Cyrillic, transliterated from sr-Latn.lang)/; print $fo $line; next; }
    my $eq = index($line, '=');
    if ($eq < 0) { print $fo $line; next; }
    print $fo substr($line, 0, $eq + 1), cyr(substr($line, $eq + 1));
}
close $fo;
