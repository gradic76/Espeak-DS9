# ui-keys.pl -- lists every text of the settings program that goes through L (the key is the
# Croatian text): literals in L.T("...") and L.F("...") in ds9\settings\*.cs, then the language
# and continent names of Voices.cs, which reach L.T through variables. One key per line, UTF-8.
# Usage: perl ds9/tools/ui-keys.pl > keys.txt   (from the repository root)
use strict;
use warnings;
use utf8;
binmode STDOUT, ':encoding(UTF-8)';

my (%seen, @keys);
sub add { my $k = shift; $k =~ s/\\"/"/g; push @keys, $k unless $seen{$k}++; }

for my $f (sort glob('ds9/settings/*.cs')) {
    open my $in, '<:encoding(UTF-8)', $f or die "$f: $!";
    local $/; my $s = <$in>; close $in;
    while ($s =~ /L\.[TF]\("((?:[^"\\]|\\.)*)"/g) { add($1); }
    if ($f =~ /Voices\.cs$/) {
        if ($s =~ /Continents = \{([^}]*)\}/) { my $c = $1; add($1) while $c =~ /"([^"]+)"/g; }
        while ($s =~ /\{ "[^"]+", "[^"]+", "([^"]+)" \}/g) { add($1); }
    }
}
print "$_\n" for @keys;
