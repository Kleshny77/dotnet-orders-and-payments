namespace PaymentsService.Tests;
using Xunit;
using payments_service.Controllers;
using payments_service.Data;
using payments_service.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using System.Threading.Tasks;

public class UnitTest1
{
    [Fact]
    public void Test1()
    {

    }

    [Fact]
    public async Task CreateAccount_ReturnsAccount()
    {
        var options = new DbContextOptionsBuilder<PaymentsDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        using var db = new PaymentsDbContext(options);
        var userId = Guid.NewGuid();
        var controller = new AccountsController(db, NullLogger<AccountsController>.Instance);
        var result = await controller.CreateAccount(new CreateAccountRequest { UserId = userId.ToString() });
        var okResult = Assert.IsType<OkObjectResult>(result);
        var acc = Assert.IsType<Account>(okResult.Value);
        Assert.Equal(userId, acc.UserId);
        Assert.Equal(0, acc.Balance);
    }
}
