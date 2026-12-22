using AwesomeAssertions;
using Soenneker.Tests.HostedUnit;


namespace Soenneker.Utils.Strings.LevenshteinDistance.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public class LevenshteinDistanceStringUtilTests : HostedUnitTest
{

    public LevenshteinDistanceStringUtilTests(Host host) : base(host)
    {
    }

    [Test]
    [Arguments(2)]
    [Arguments(7)]
    [Arguments(8)]
    [Arguments(9)]
    [Arguments(16)]
    [Arguments(17)]
    [Arguments(64)]
    [Arguments(65)]
    public void Widely_separated_substitutions_return_exact_distance(int edits)
    {
        string text = new string('a', edits > 17 ? 2049 : 513);
        char[] changed = text.ToCharArray();
        for (int i = 0; i < edits; i++)
            changed[i * (text.Length - 1) / (edits - 1)] = '\u03bb';

        LevenshteinDistanceStringUtil.ComputeDistance(text, new string(changed)).Should().Be(edits);
    }

    [Test]
    public void Long_shifted_runs_allow_gaps_in_both_directions()
    {
        string run = new string('a', 256) + new string('b', 256);
        LevenshteinDistanceStringUtil.ComputeDistance("x" + run, run + "y").Should().Be(2);
        LevenshteinDistanceStringUtil.ComputeDistance(run + "yz", "x" + run).Should().Be(3);
        LevenshteinDistanceStringUtil.ComputeDistance("x" + run, run + "yz").Should().Be(3);
    }

    [Test]
    [Arguments(129)]
    [Arguments(513)]
    public void Interleaved_characters_and_a_missing_symbol_match_expected_scores(int length)
    {
        string pattern = new string('a', length / 2) + "\ud800" + new string('b', length - length / 2 - 1);
        string text = "!" + string.Join("!", pattern.ToCharArray()) + "!";
        string missing = text.Replace('\ud800', '?');

        LevenshteinDistanceStringUtil.ComputeDistance(text, pattern).Should().Be(text.Length - length);
        LevenshteinDistanceStringUtil.ComputeDistance(pattern, text).Should().Be(text.Length - length);
        LevenshteinDistanceStringUtil.ComputeDistance(missing, pattern).Should().Be(text.Length - length + 1);
        LevenshteinDistanceStringUtil.ComputeDistance(pattern, missing).Should().Be(text.Length - length + 1);
    }

    [Test]
    [Arguments(17)]
    [Arguments(24)]
    [Arguments(32)]
    [Arguments(33)]
    [Arguments(48)]
    [Arguments(64)]
    [Arguments(65)]
    [Arguments(127)]
    [Arguments(128)]
    [Arguments(129)]
    [Arguments(513)]
    public void Mixed_alphabets_match_the_reference_row(int length)
    {
        // The last five symbols share a lookup slot. Include NUL and unpaired UTF-16 code units.
        foreach (string alphabet in new[] { "abcd", "a\0\u00e9\u03a9\ud800", "\0\u0081\u0102\u0183\u0204" })
        {
            var random = new System.Random(length);
            string Make() => string.Create(length, alphabet, (result, chars) =>
            {
                for (int i = 0; i < result.Length; i++)
                    result[i] = chars[random.Next(chars.Length)];
            });

            string first = "!" + Make() + "?";
            string second = Make();
            var row = new int[length + 1];
            for (int j = 1; j <= length; j++)
                row[j] = j;

            foreach (char c in first)
            {
                int diagonal = row[0];
                row[0]++;
                for (int j = 1; j <= length; j++)
                {
                    int above = row[j];
                    row[j] = c == second[j - 1] ? diagonal : 1 + System.Math.Min(diagonal, System.Math.Min(above, row[j - 1]));
                    diagonal = above;
                }
            }

            LevenshteinDistanceStringUtil.ComputeDistance(first, second).Should().Be(row[^1]);
        }
    }

    [Test]
    [Arguments(3)]
    [Arguments(8)]
    [Arguments(16)]
    [Arguments(17)]
    [Arguments(63)]
    [Arguments(64)]
    [Arguments(65)]
    [Arguments(1027)]
    public void Unicode_and_null_characters_do_not_match_block_padding(int length)
    {
        string first = "λ" + new string('界', length - 2) + "\0";
        string second = "\0" + new string('界', length - 2) + "λ";
        LevenshteinDistanceStringUtil.ComputeDistance(first, second).Should().Be(2);
    }

    [Test]
    [Arguments(63)]
    [Arguments(64)]
    [Arguments(65)]
    [Arguments(128)]
    [Arguments(129)]
    [Arguments(1024)]
    [Arguments(1025)]
    public void Distance_counts_edits_across_word_boundaries(int length)
    {
        string middle = new string('a', length - 2);
        string first = "x" + middle + "y";
        string second = "λ" + middle.Insert(middle.Length / 2, "!") + "z";

        LevenshteinDistanceStringUtil.ComputeDistance(first, second).Should().Be(3);
        LevenshteinDistanceStringUtil.ComputeDistance(second, first).Should().Be(3);
    }

    [Test]
    [Arguments("", "", 1)] // Two empty strings are identical
    [Arguments("abc", "", 0)] // Completely different (non-overlapping) strings
    [Arguments("", "xyz", 0)] // Completely different (non-overlapping) strings
    [Arguments("kitten", "sitting", 0.5714)] // Levenshtein Distance = 3, max length = 7
    [Arguments("kitten", "kitten", 1)] // Identical strings
    [Arguments("abc", "def", 0)] // Completely different strings
    [Arguments("abcdef", "abc", 0.5)] // Levenshtein Distance = 3, max length = 6
    [Arguments("abc", "abcd", 0.75)] // Levenshtein Distance = 1, max length = 4
    [Arguments("this is sitting on a porch", "this is sitting", 0.576)] // Adjusted based on edits
    [Arguments("the cat sat on a hat", "sad on a hat", 0.55)] // Adjusted for deletions
    [Arguments("this is a test", "this is another test", 0.7)] // Adjusted for substitutions and insertions
    public void CalculateSimilarity_Returns_Correct_Similarity_Score(string str1, string str2, double expectedScore)
    {
        double similarityScore = LevenshteinDistanceStringUtil.Calculate(str1, str2);

        similarityScore.Should().BeApproximately(expectedScore, 0.001);
    }
}

