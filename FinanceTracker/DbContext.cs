using MongoDB.Driver;

namespace FinanceTracker
{
    public class DbContext
    {
        private readonly IMongoDatabase _database;

        public DbContext()
        {
            var client = new MongoClient("mongodb://localhost:27017");
            _database = client.GetDatabase("FinanceDb");
        }

        public IMongoCollection<Transaction> Transactions =>
            _database.GetCollection<Transaction>("transactions");
    }
}