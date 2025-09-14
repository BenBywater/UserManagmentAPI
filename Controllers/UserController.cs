using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading;

namespace MyFirstApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        // In-memory user store for demonstration
        private static List<User> users = new List<User>();
        private static readonly object _lock = new object();

        // GET: api/user
        [HttpGet]
        public ActionResult<IEnumerable<User>> GetAll()
        {
            try
            {
                // Simulate performance bottleneck detection
                if (users.Count > 1000)
                {
                    return StatusCode(503, "Too many users. Please try again later.");
                }
                // Return a copy to avoid thread issues
                List<User> userCopy;
                lock (_lock)
                {
                    userCopy = new List<User>(users);
                }
                return Ok(userCopy);
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { Message = "An error occurred while retrieving users.", Details = ex.Message });
            }
        }

        // GET: api/user/{id}
        [HttpGet("{id}")]
        public ActionResult<User> GetById(int id)
        {
            try
            {
                User? user;
                lock (_lock)
                {
                    user = users.Find(u => u.Id == id);
                }
                if (user == null)
                    return NotFound(new { Message = $"User with id {id} not found." });
                return Ok(user);
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { Message = "An error occurred while retrieving the user.", Details = ex.Message });
            }
        }

        // POST: api/user
        [HttpPost]
        public ActionResult<User> Create([FromBody] UserDto userDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                // Additional validation: check for duplicate email
                lock (_lock)
                {
                    if (users.Exists(u => u.Email == userDto.Email))
                    {
                        return Conflict(new { Message = "A user with this email already exists." });
                    }
                }

                var user = new User
                {
                    Id = GetNextId(),
                    Name = userDto.Name,
                    Email = userDto.Email
                };

                lock (_lock)
                {
                    users.Add(user);
                }
                return CreatedAtAction(nameof(GetById), new { id = user.Id }, user);
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { Message = "An error occurred while creating the user.", Details = ex.Message });
            }
        }

        // PUT: api/user/{id}
        [HttpPut("{id}")]
        public IActionResult Update(int id, [FromBody] UserDto updatedUser)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                lock (_lock)
                {
                    var user = users.Find(u => u.Id == id);
                    if (user == null)
                        return NotFound(new { Message = $"User with id {id} not found." });

                    // Additional validation: check for duplicate email (excluding current user)
                    if (users.Exists(u => u.Email == updatedUser.Email && u.Id != id))
                    {
                        return Conflict(new { Message = "Another user with this email already exists." });
                    }

                    user.Name = updatedUser.Name;
                    user.Email = updatedUser.Email;
                }
                return NoContent();
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { Message = "An error occurred while updating the user.", Details = ex.Message });
            }
        }

        // DELETE: api/user/{id}
        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            try
            {
                lock (_lock)
                {
                    var user = users.Find(u => u.Id == id);
                    if (user == null)
                        return NotFound(new { Message = $"User with id {id} not found." });

                    users.Remove(user);
                }
                return NoContent();
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { Message = "An error occurred while deleting the user.", Details = ex.Message });
            }
        }

        // Helper to get next user Id (thread-safe)
        private int GetNextId()
        {
            lock (_lock)
            {
                return users.Count == 0 ? 1 : users[users.Count - 1].Id + 1;
            }
        }
    }

    // DTO for input validation
    public class UserDto
    {
        [Required(ErrorMessage = "Name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 100 characters.")]
        public required string Name { get; set; }

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email address.")]
        public required string Email { get; set; }
    }

    // Simple User model for demonstration
    public class User
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public required string Email { get; set; }
    }
}