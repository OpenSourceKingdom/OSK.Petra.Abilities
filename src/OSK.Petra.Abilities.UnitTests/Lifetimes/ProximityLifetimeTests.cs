using Moq;
using OSK.Petra.Abilities.Lifetimes;
using OSK.Petra.Abilities.Models;
using OSK.Petra.Abilities.Ports;

namespace OSK.Petra.Abilities.UnitTests.Lifetimes;

public class ProximityLifetimeTests
{
    #region Variables

    private readonly Mock<IServiceProvider> _mockServiceProvider;
    private readonly Mock<IParticipantDistanceCalculator> _mockDistanceCalculator;
    private readonly Mock<IAbilityUser> _mockInitiator;
    private readonly Mock<IAbilityTarget> _mockOwner;
    private readonly Mock<IEffectContext> _mockContext;
    private readonly ProximityLifetime _sut;

    #endregion

    #region Constructors

    public ProximityLifetimeTests()
    {
        _mockDistanceCalculator = new Mock<IParticipantDistanceCalculator>();
        _mockServiceProvider = new Mock<IServiceProvider>();
        _mockServiceProvider.Setup(provider => provider.GetService(typeof(IParticipantDistanceCalculator)))
            .Returns(_mockDistanceCalculator.Object);

        _mockInitiator = new Mock<IAbilityUser>();
        _mockOwner = new Mock<IAbilityTarget>();

        _mockContext = new Mock<IEffectContext>();
        _mockContext.Setup(context => context.Services).Returns(_mockServiceProvider.Object);
        _mockContext.Setup(context => context.Initiator).Returns(_mockInitiator.Object);
        _mockContext.Setup(context => context.Owner).Returns(_mockOwner.Object);

        _sut = new ProximityLifetime(10f);
    }

    #endregion

    #region ProximityLifetime

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void ProximityLifetime_InvalidMaxDistance_ThrowsArgumentOutOfRangeException(float maxDistance)
    {
        // Arrange

        // Act
        var act = () => new ProximityLifetime(maxDistance);

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(act);
    }

    #endregion

    #region IsComplete

    [Theory]
    [InlineData(0f, false)]
    [InlineData(10f, false)]
    [InlineData(10.1f, true)]
    [InlineData(float.NaN, true)]
    public void IsComplete_DistanceFromInitiatorToOwner_ReturnsWhetherBeyondMaxDistance(float distance, bool expected)
    {
        // Arrange
        SetDistance(distance);

        // Act
        var result = _sut.IsComplete(_mockContext.Object);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void IsComplete_NoDistanceCalculatorRegistered_ThrowsInvalidOperationException()
    {
        // Arrange
        _mockServiceProvider.Setup(provider => provider.GetService(typeof(IParticipantDistanceCalculator)))
            .Returns(null!);

        // Act
        Action act = () => _sut.IsComplete(_mockContext.Object);

        // Assert
        Assert.Throws<InvalidOperationException>(act);
    }

    #endregion

    #region GetCompletionProgress

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(2.5f, 0.25f)]
    [InlineData(10f, 1f)]
    [InlineData(20f, 1f)]
    [InlineData(-5f, 0f)]
    [InlineData(float.NaN, 1f)]
    public void GetCompletionProgress_Distance_ReturnsClampedShareOfMaxDistance(float distance, float expected)
    {
        // Arrange
        SetDistance(distance);

        // Act
        var result = _sut.GetCompletionProgress(_mockContext.Object);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void GetCompletionProgress_ZeroMaxDistanceAndZeroDistance_ReturnsOne()
    {
        // Arrange
        var lifetime = new ProximityLifetime(0f);
        SetDistance(0f);

        // Act
        var result = lifetime.GetCompletionProgress(_mockContext.Object);

        // Assert
        Assert.Equal(1f, result);
    }

    #endregion

    #region Helpers

    private void SetDistance(float distance)
    {
        _mockDistanceCalculator.Setup(calculator => calculator.GetDistance(_mockInitiator.Object, _mockOwner.Object))
            .Returns(distance);
    }

    #endregion
}
