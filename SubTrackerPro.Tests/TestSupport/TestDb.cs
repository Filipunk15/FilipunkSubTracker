using Microsoft.EntityFrameworkCore;
using SubTrackerPro.Server.Data;

namespace SubTrackerPro.Tests.TestSupport;

public static class TestDb
{
    public static AppDbContext Create()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }
}
