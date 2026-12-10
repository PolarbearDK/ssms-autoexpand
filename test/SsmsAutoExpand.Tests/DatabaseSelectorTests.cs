namespace SsmsAutoExpand.Tests;

public class DatabaseSelectorTests
{
    [Fact]
    public void Requested_database_that_exists_is_selected()
    {
        // Arrange
        string[] userDatabases = ["OrderDb", "ProductDb"];

        // Act
        var selected = DatabaseSelector.Select("ProductDb", userDatabases);

        // Assert
        selected.Should().Be("ProductDb");
    }

    [Fact]
    public void Requested_database_matches_ignoring_case_and_returns_the_tree_spelling()
    {
        // Arrange
        string[] userDatabases = ["OrderDb", "ProductDb"];

        // Act
        var selected = DatabaseSelector.Select("productdb", userDatabases);

        // Assert
        selected.Should().Be("ProductDb");
    }

    [Theory]
    [InlineData("My DB")]
    [InlineData("a[b]")]
    [InlineData("Sales-2026.Archive")]
    public void Requested_database_with_special_characters_is_matched_exactly(string name)
    {
        // Arrange
        string[] userDatabases = ["My", "DB", "a", "b", "Sales", name];

        // Act
        var selected = DatabaseSelector.Select(name, userDatabases);

        // Assert
        selected.Should().Be(name);
    }

    [Fact]
    public void Requested_database_that_is_missing_selects_none()
    {
        // Arrange
        string[] userDatabases = ["ProductDb"];

        // Act
        var selected = DatabaseSelector.Select("ProductDbOld", userDatabases);

        // Assert
        selected.Should().BeNull();
    }

    [Fact]
    public void Requested_system_database_selects_none_even_when_one_user_database_exists()
    {
        // Arrange
        string[] userDatabases = ["ProductDb"];

        // Act
        var selected = DatabaseSelector.Select("master", userDatabases);

        // Assert
        selected.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Default_with_exactly_one_user_database_selects_it(string? requestedDatabase)
    {
        // Arrange
        string[] userDatabases = ["ProductDb"];

        // Act
        var selected = DatabaseSelector.Select(requestedDatabase, userDatabases);

        // Assert
        selected.Should().Be("ProductDb");
    }

    [Fact]
    public void Default_with_no_user_databases_selects_none()
    {
        // Act
        var selected = DatabaseSelector.Select(null, []);

        // Assert
        selected.Should().BeNull();
    }

    [Fact]
    public void Default_with_several_user_databases_selects_none()
    {
        // Arrange
        string[] userDatabases = ["OrderDb", "ProductDb"];

        // Act
        var selected = DatabaseSelector.Select(null, userDatabases);

        // Assert
        selected.Should().BeNull();
    }
}
