# check-lang.pl -- every ds9\settings\jezici\*.lang against the texts in the code (ui-keys.pl):
# missing and extra keys, empty values, {0} and & that do not match the English.
# Usage: perl ds9/tools/check-lang.pl   (from the repository root); exit 1 when something is wrong.
use strict;
use warnings;
use utf8;
binmode STDOUT, ':encoding(UTF-8)';

my @keys = map { chomp; $_ } `perl ds9/tools/ui-keys.pl`;
utf8::decode($_) for @keys;
my %want = map { $_ => 1 } @keys;

sub load {
    my $f = shift; my %d;
    open my $in, '<:encoding(UTF-8)', $f or die "$f: $!";
    while (<$in>) { s/\r?\n$//; next if /^#/ || !length; my $i = index($_, '='); $d{substr($_, 0, $i)} = substr($_, $i + 1) if $i > 0; }
    return \%d;
}

my $en = load('ds9/settings/jezici/en.lang');
my $bad = 0;
for my $f (sort glob('ds9/settings/jezici/*.lang')) {
    my $d = load($f); my @p;
    for my $k (@keys) {
        if (!exists $d->{$k}) { push @p, "nema: $k"; next; }
        my $v = $d->{$k};
        if ($v eq '') { push @p, "prazno: $k"; next; }
        my $src = $en->{$k} // $k;
        push @p, "{0}: $k" if ($src =~ /\{0\}/) != ($v =~ /\{0\}/);
        my $a1 = () = $src =~ /&/g; my $a2 = () = $v =~ /&/g;
        push @p, "&: $k = $v" if $a1 != $a2;
    }
    for my $k (keys %$d) { push @p, "visak: $k" unless $want{$k}; }
    my $n = $f; $n =~ s{.*/}{};
    if (@p) { $bad++; print "$n:\n", map { "  $_\n" } @p; } else { print "$n: u redu\n"; }
}
exit($bad ? 1 : 0);
