using FinancialTransactionAPI.DTOs;
using FinancialTransactionAPI.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FinancialTransactionAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TransactionsController : ControllerBase
    {
        private readonly ITransactionService _service;
        public TransactionsController(ITransactionService service) => _service = service;

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? customerName, [FromQuery] string? customerEmail, [FromQuery] string? customerPhone, [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? status, [FromQuery] string? type)
        {
            try
            {
                var items = await _service.GetAllAsync(customerName, customerEmail, customerPhone, from, to, status, type);
                return Ok(new { success = true, message = "Transactions retrieved.", data = items });
            }
            catch (Exception)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { success = false, error = "Failed to retrieve transactions." });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateTransactionDto dto)
        {
            try
            {
                var created = await _service.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = created.TransactionId }, new { success = true, message = "Transaction created.", data = created });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, error = ex.Message });
            }
            catch (Exception)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { success = false, error = "An unexpected error occurred while creating the transaction." });
            }
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            try
            {
                var tx = await _service.GetByIdAsync(id);
                if (tx == null) return NotFound(new { success = false, error = $"Transaction with id {id} not found." });
                return Ok(new { success = true, message = "Transaction retrieved.", data = tx });
            }
            catch (Exception)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { success = false, error = "Failed to retrieve transaction." });
            }
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateTransactionDto dto)
        {
            try
            {
                var ok = await _service.UpdateAsync(id, dto);
                if (!ok) return NotFound(new { success = false, error = $"Transaction with id {id} not found." });
                return Ok(new { success = true, message = "Transaction updated.", transactionId = id });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, error = ex.Message });
            }
            catch (Exception)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { success = false, error = "An unexpected error occurred while updating the transaction." });
            }
        }

        // Soft delete (mark IsDeleted=true)
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> SoftDelete(int id)
        {
            try
            {
                var ok = await _service.SoftDeleteAsync(id);
                if (!ok) return NotFound(new { success = false, error = $"Transaction with id {id} not found." });
                return Ok(new { success = true, message = "Transaction soft-deleted.", transactionId = id });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, error = ex.Message });
            }
            catch (Exception)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { success = false, error = "An unexpected error occurred while deleting the transaction." });
            }
        }

        // Hard delete: permanently remove
        [HttpDelete("{id:int}/hard")]
        public async Task<IActionResult> HardDelete(int id)
        {
            try
            {
                var ok = await _service.HardDeleteAsync(id);
                if (!ok) return NotFound(new { success = false, error = $"Transaction with id {id} not found." });
                return Ok(new { success = true, message = "Transaction permanently deleted.", transactionId = id });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, error = ex.Message });
            }
            catch (Exception)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { success = false, error = "An unexpected error occurred while permanently deleting the transaction." });
            }
        }

        // Void (set status to Voided)
        [HttpPost("{id:int}/void")]
        public async Task<IActionResult> Void(int id)
        {
            try
            {
                var ok = await _service.VoidAsync(id);
                if (!ok) return NotFound(new { success = false, error = $"Transaction with id {id} not found or cannot be voided." });
                return Ok(new { success = true, message = "Transaction voided.", transactionId = id });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, error = ex.Message });
            }
            catch (Exception)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { success = false, error = "An unexpected error occurred while voiding the transaction." });
            }
        }

        [HttpGet("summary")]
        public async Task<IActionResult> Summary([FromQuery] string? customerName, [FromQuery] string? customerEmail, [FromQuery] string? customerPhone, [FromQuery] DateTime? from, [FromQuery] DateTime? to)
        {
            try
            {
                var sum = await _service.GetSummaryAsync(customerName, customerEmail, customerPhone, from, to);
                if (sum.TotalTransactions == 0)
                    return Ok(new { success = true, message = "No transactions found for the supplied filters.", summary = sum });

                return Ok(new { success = true, message = "Transaction summary retrieved.", summary = sum });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, error = ex.Message });
            }
            catch (Exception)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { success = false, error = "An unexpected error occurred while generating the summary." });
            }
        }
    }
}
