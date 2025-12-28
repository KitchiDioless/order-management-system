using System.Data.Common;

namespace ProductService.Application.Ports.Repositories;

public interface IConnectionProvider
{
    DbConnection GetConnection();
}