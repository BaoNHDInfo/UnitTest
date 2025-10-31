using System.Dynamic;
using System.Security.AccessControl;
using System.Threading.Tasks;
using Moq;
using Shouldly;

public class User
{
    public string Id { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Username { get; set; } = null!;
    public string Perms { get; set; } = null!;
}

public class Document
{
    public string Id { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Content { get; set; }  = null!;
}

public interface IUserService
{
    User AddUser(User user);
    User GetUser(string name);
}

public interface IDocumentService
{
    Document GetDocument(string id);
    Document WriteDocument(Document document);
}

public interface ICurrentUserService
{
    User GetCurrentUser();
}

public class UserService : IUserService
{
    public List<User> users = new List<User>();
    public User AddUser(User user)
    {
        var existingUser = users.FirstOrDefault(x => x.Id.Equals(user.Id));
        if (existingUser is not null)
        {
            throw new Exception();
        }
        users.Add(user);

        return users.FirstOrDefault(x => x.Id.Equals(user.Id))!;
    }

    public User GetUser(string id)
    {
        var result = users.FirstOrDefault(x => x.Id.Equals(id))!;
        if (result is null)
        {
            throw new KeyNotFoundException();
        }
        return result;
    }
}

public class DocumentService : IDocumentService
{
    private readonly ICurrentUserService _curentUserService;

    public DocumentService(ICurrentUserService currentUserService)
    {
        _curentUserService = currentUserService;
    }

    public List<Document> documents = new List<Document>();
    public Document GetDocument(string id)
    {
        var currentUser = _curentUserService.GetCurrentUser();
        
        if (!currentUser.Perms.Split().Contains("read"))
        {
            throw new PrivilegeNotHeldException();
        }

        var document = documents.FirstOrDefault(x => x.Id.Equals(id));

        if (document is null)
        {
            throw new KeyNotFoundException();
        }

        return document;
    }

    public Document WriteDocument(Document document)
    {
        var currentUser = _curentUserService.GetCurrentUser();
        
        if (!currentUser.Perms.Split().Contains("write"))
        {
            throw new PrivilegeNotHeldException();
        }

        var existingDocument = documents.FirstOrDefault(x => x.Id.Equals(document.Id));

        if (existingDocument is not null)
        {
            throw new Exception();
        }

        documents.Add(document);

        return documents.FirstOrDefault(x => x.Id.Equals(document.Id))!;
    }
}

[TestClass]
public class UnitTestWithMoq
{
    [TestMethod]
    public void AddUser_ShouldReturnUser()
    {
        var userService = new UserService();

        var testUser = new User
        {
            Id = "1",
            Name = "Test User",
            Username = "TestUser123",
            Perms = "read write"
        };

        var result = userService.AddUser(testUser);

        result.ShouldBe(testUser);
    }

    [TestMethod]
    public void AddUser_ShouldThrowException_IfUserExists()
    {
        var userService = new UserService();

        var testUser = new User
        {
            Id = "1",
            Name = "Test User",
            Username = "TestUser123",
            Perms = "read write"
        };

        var testUser2 = new User
        {
            Id = "1",
            Name = "Test User",
            Username = "TestUser123",
            Perms = "read write"
        };

        userService.AddUser(testUser);

        Should.Throw<Exception>(() =>
        {
            userService.AddUser(testUser2);
        });
    }

    [TestMethod]
    public void GetUser_ShouldReturnUser()
    {
        var userService = new UserService();

        var user = new User
        {
            Id = "1",
            Name = "Test User",
            Username = "TestUser123",
            Perms = "read write"
        };

        userService.AddUser(user);

        var result = userService.GetUser(user.Id);

        result.ShouldBe(user);
    }

    [TestMethod]
    public void GetUser_ShouldThrowException_IfUserDoesNotExist()
    {
        var userService = new UserService();

        var user = new User
        {
            Id = "1",
            Name = "Test User",
            Username = "TestUser123",
            Perms = "read write"
        };

        Should.Throw<KeyNotFoundException>(() =>
        {
            userService.GetUser(user.Id);
        });
    }

    [TestMethod]
    public void WriteDocument_ShouldReturnDocument_IfUserHasPerm()
    {
        var mockCurrentUserService = new Mock<ICurrentUserService>();
        mockCurrentUserService.Setup(x => x.GetCurrentUser()).Returns(new User
        {
            Name = "current user",
            Username = "test",
            Perms = "write",
        });

        var documentService = new DocumentService(mockCurrentUserService.Object);

        var doc = new Document
        {
            Id = "1",
            Name = "test",
            Content = "test"
        };

        var result = documentService.WriteDocument(doc);

        result.ShouldBe(doc);
    }

    [TestMethod]
    public void WriteDocument_ShouldThrowException_IfUserDoesNotHavePerm()
    {
        var mockCurrentUserService = new Mock<ICurrentUserService>();
        mockCurrentUserService.Setup(x => x.GetCurrentUser()).Returns(new User
        {
            Name = "current user",
            Username = "test",
            Perms = "read",
        });

        var documentService = new DocumentService(mockCurrentUserService.Object);

        var doc = new Document
        {
            Id = "1",
            Name = "test",
            Content = "test"
        };

        Should.Throw<PrivilegeNotHeldException>(() => documentService.WriteDocument(doc));
    }

    [TestMethod]
    public void GetDocument_ShouldReturnDocument_IfUserHasPerm()
    {
        var mockCurrentUserService = new Mock<ICurrentUserService>();
        mockCurrentUserService.Setup(x => x.GetCurrentUser()).Returns(new User
        {
            Name = "current user",
            Username = "test",
            Perms = "read",
        });

        var documentService = new DocumentService(mockCurrentUserService.Object);

        var doc = new Document
        {
            Id = "1",
            Name = "test",
            Content = "test",
        };

        documentService.documents.Add(doc);

        var result = documentService.GetDocument("1");

        result.ShouldBe(doc);
    }

    [TestMethod]
    public void GetDocument_ShouldThrowException_IfUserDoesNotHavePerm()
    {
        var mockCurrentUserService = new Mock<ICurrentUserService>();
        mockCurrentUserService.Setup(x => x.GetCurrentUser()).Returns(new User
        {
            Name = "current user",
            Username = "test",
            Perms = "write",
        });

        var documentService = new DocumentService(mockCurrentUserService.Object);

        var doc = new Document
        {
            Id = "1",
            Name = "test",
            Content = "test",
        };

        documentService.documents.Add(doc);

        Should.Throw<PrivilegeNotHeldException>(() => documentService.GetDocument("1"));
    }

    [TestMethod]
    public void GetDocument_ShouldThrowException_IfDocumentDoesNotExist()
    {
        var mockCurrentUserService = new Mock<ICurrentUserService>();
        mockCurrentUserService.Setup(x => x.GetCurrentUser()).Returns(new User
        {
            Name = "current user",
            Username = "test",
            Perms = "read",
        });

        var documentService = new DocumentService(mockCurrentUserService.Object);

        Should.Throw<KeyNotFoundException>(() => documentService.GetDocument("1"));
    }

    [TestMethod]
    public void WriteDocument_ShouldThrowException_IfDocumentExists()
    {
        var mockCurrentUserService = new Mock<ICurrentUserService>();
        mockCurrentUserService.Setup(x => x.GetCurrentUser()).Returns(new User
        {
            Name = "current user",
            Username = "test",
            Perms = "write",
        });

        var documentService = new DocumentService(mockCurrentUserService.Object);

        var doc = new Document
        {
            Id = "1",
            Name = "test",
            Content = "test",
        };

        documentService.documents.Add(doc);

        Should.Throw<Exception>(() => documentService.WriteDocument(doc));
    }
}