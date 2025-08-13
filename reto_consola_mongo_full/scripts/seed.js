// Run with: mongosh "mongodb://localhost:27017/retodb" seed.js
db.users.insertOne({ email: "admin@example.com", passwordHash: "", role: "admin", createdAt: new Date() });
db.products.insertMany([
  { name: "Keyboard", price: 499.99, stock: 10 },
  { name: "Mouse", price: 299.99, stock: 25 }
]);
print("Seed inserted. Remember to set a password for admin via /auth/register or update.");
