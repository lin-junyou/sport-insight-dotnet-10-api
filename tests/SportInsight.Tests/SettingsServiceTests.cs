using Moq;
using SportInsight.Core.DTOs.Settings;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Service.Services;
using Xunit;

namespace SportInsight.Tests;

public class SettingsServiceTests
{
    private readonly Mock<ISiteSettingsRepository> _repo = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly SettingsService _sut;

    public SettingsServiceTests()
    {
        _sut = new SettingsService(_repo.Object, _uow.Object);
    }

    [Fact]
    public async Task GetAsync_returns_registration_open_true_when_no_existing_row()
    {
        // GetOrCreateAsync returns a brand-new default SiteSetting (RegistrationOpen = true)
        _repo
            .Setup(r => r.GetOrCreateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SiteSetting { RegistrationOpen = true });

        var result = await _sut.GetAsync();

        Assert.True(result.RegistrationOpen);
    }

    [Fact]
    public async Task UpdateAsync_change_is_reflected_in_IsRegistrationOpenAsync()
    {
        // Both calls share the same tracked object; modifying it in UpdateAsync is
        // immediately visible to subsequent reads via the same mock reference.
        var setting = new SiteSetting { RegistrationOpen = true };
        _repo.Setup(r => r.GetOrCreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(setting);

        await _sut.UpdateAsync(new UpdateSiteSettingsRequest(RegistrationOpen: false));
        var isOpen = await _sut.IsRegistrationOpenAsync();

        Assert.False(isOpen);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
