using System;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace FinanceTracker
{
    public class Transaction
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("title")]
        public string Title { get; set; } = string.Empty;

        [BsonElement("amount")]
        public decimal Amount { get; set; }

        [BsonElement("type")]
        public string Type { get; set; } = "expense"; // "expense" или "income"

        [BsonElement("category")]
        public string Category { get; set; } = string.Empty;

        [BsonElement("date")]
        public DateTime Date { get; set; } = DateTime.Now;

        [BsonElement("note")]
        public string? Note { get; set; }
    }
}