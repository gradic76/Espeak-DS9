# jaws-sbl-variants.pl -- makes the Serbian and Bosnian sections of JAWS's SAPI 5 symbol file from the
# Croatian one (ds9\jaws\sapi5x-hr.sbl). Same voice (hbs), same symbols passed through; only the
# words for punctuation differ, and the section is chosen by the voice's LCID (sr 0x241a, bs 0x141a,
# as the settings program and the setup write them).
# Usage: perl ds9/tools/jaws-sbl-variants.pl ds9/jaws
use strict;
use warnings;
use utf8;

my $dir = shift or die "usage: jaws-sbl-variants.pl <jaws folder>\n";
open my $fi, '<:encoding(UTF-8)', "$dir/sapi5x-hr.sbl" or die $!;
my $hr = do { local $/; <$fi> };
close $fi;

# both: tačka, uzvičnik, krst, trougao
my @common = (
    ['točk', 'tačk'], ['točaka', 'tačaka'], ['uskličnik', 'uzvičnik'], ['dvostruki križ', 'dvostruki krst'], ['križ', 'krst'],
    ['trokutić', 'trouglić'],
);
# Serbian: ekavian and Serbian words
my @sr = (
    ['prekinuta okomita crta', 'isprekidana uspravna crta'], ['okomita crta', 'uspravna crta'], ['okomiti tabulator', 'vertikalni tabulator'],
    ['zvjezdica', 'zvezdica'], ['lijevo', 'levo'], ['bijeli', 'beli'], ['prijelom', 'prelom'], ['nelomljiva crtica', 'neprelomna crtica'],
);

sub make {
    my ($lcid, $name, @pairs) = @_;
    my $t = $hr;
    $t =~ s/\[0x41a\]/[$lcid]/ or die "no [0x41a]";
    $t =~ s/; eSpeak DS9: Croatian section/; eSpeak DS9: $name section (made from the Croatian one by ds9\\tools\\jaws-sbl-variants.pl)/;
    for my $p (@pairs) { my ($a, $b) = @$p; $t =~ s/\Q$a\E/$b/g; }
    return $t;
}

# Serbian twice: 0x81a, the code JAWS keeps in a profile as Serbian Latin (measured 2026-12-30), and
# 0x241a, the current Windows code, for a voice registered with it.
for my $o (['sr', ['0x81a', '0x241a'], 'Serbian', @common, @sr], ['bs', ['0x141a'], 'Bosnian', @common]) {
    my ($code, $lcids, $name, @pairs) = @$o;
    open my $fo, '>:encoding(UTF-8)', "$dir/sapi5x-$code.sbl" or die $!;
    print $fo join("\n", map { make($_, $name, @pairs) } @$lcids);
    close $fo;
}
