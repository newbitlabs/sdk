namespace System.Diagnostics;

/// <summary>
/// Provides members adding tags to a <see cref="TagList"/> unless their keys are present.
/// </summary>
public static class TagListExtensions
{
    /// <param name="tagList">The tag list to add to.</param>
    extension(ref TagList tagList)
    {
        /// <summary>
        /// Adds <paramref name="key"/>/<paramref name="value"/> to the list unless it already contains a tag with that key.
        /// </summary>
        public void TryAdd(string key, object? value)
        {
            foreach (var tag in tagList)
            {
                if (tag.Key == key)
                {
                    return;
                }
            }

            tagList.Add(key, value);
        }

        /// <summary>
        /// Adds each of <paramref name="tags"/> to the list unless the list, or an earlier one of <paramref name="tags"/>, has
        /// its key, walking the list once.
        /// </summary>
        public void TryAddRange(params ReadOnlySpan<(string Key, object? Value)> tags)
        {
            if (tags.Length == 0)
            {
                return;
            }

            Span<bool> found = tags.Length <= 8 ? stackalloc bool[tags.Length] : new bool[tags.Length];

            foreach (var tag in tagList)
            {
                for (var i = 0; i < tags.Length; i++)
                {
                    if (!found[i] && tag.Key == tags[i].Key)
                    {
                        found[i] = true;
                    }
                }
            }

            for (var i = 0; i < tags.Length; i++)
            {
                if (found[i])
                {
                    continue;
                }

                tagList.Add(tags[i].Key, tags[i].Value);
                for (var j = i + 1; j < tags.Length; j++)
                {
                    if (tags[j].Key == tags[i].Key)
                    {
                        found[j] = true;
                    }
                }
            }
        }
    }
}
