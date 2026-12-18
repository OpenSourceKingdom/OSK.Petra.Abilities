using Moq;
using OSK.Petra.Abilities.Lifetimes;
using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.UnitTests.Lifetimes;

public class PermanentLifetimeTests
{
    #region Variables

    private readonly Mock<IEffectContext> _mockContext;
    private readonly PermanentLifetime _sut;

    #endregion

    #region Constructors

    public PermanentLifetimeTests()
    {
        _mockContext = new Mock<IEffectContext>();
        _mockContext.Setup(context => context.Runtime).Returns(TimeSpan.FromDays(365));

        _sut = new PermanentLifetime();
    }

    #endregion

    #region IsComplete

    [Fact]
    public void IsComplete_LongRuntime_ReturnsFalse()
    {
        // Arrange

        // Act
        var result = _sut.IsComplete(_mockContext.Object);

        // Assert
        Assert.False(result);
    }

    #endregion

    #region GetCompletionProgress

    [Fact]
    public void GetCompletionProgress_LongRuntime_ReturnsZero()
    {
        // Arrange

        // Act
        var result = _sut.GetCompletionProgress(_mockContext.Object);

        // Assert
        Assert.Equal(0f, result);
    }

    #endregion
}
