using Microsoft.AspNetCore.Mvc;
using sodoff.Attributes;
using sodoff.Model;
using sodoff.Services;
using sodoff.Util;

namespace sodoff.Controllers.Common;
public class ContentKeyValueController : Controller {

    private KeyValueService keyValueService;

    public ContentKeyValueController(KeyValueService keyValueService) {
        this.keyValueService = keyValueService;
    }

    [HttpPost]
    [Produces("application/xml")]
    [Route("ContentWebService.asmx/GetKeyValuePair")]
    [Route("ContentWebService.asmx/GetKeyValuePairByUserID")]
    [VikingSession(Mode = VikingSession.Modes.VIKING_OR_USER, UseLock = false)]
    public async Task<Schema.PairData?> GetKeyValuePairByUserID(User? user, Viking? viking, [FromForm] int pairId, [FromForm] string? userId) {
        Model.PairData? pair = await keyValueService.GetPairData(user, viking, userId, pairId);

        return keyValueService.ModelToSchema(pair);
    }

    [HttpPost]
    [Produces("application/xml")]
    [Route("ContentWebService.asmx/SetKeyValuePair")]
    [Route("ContentWebService.asmx/SetKeyValuePairByUserID")]
    [VikingSession(Mode = VikingSession.Modes.VIKING_OR_USER, UseLock = true)]
    public async Task<IActionResult> SetKeyValuePairByUserID(User? user, Viking? viking, [FromForm] int pairId, [FromForm] string contentXML, [FromForm] string? userId) {
        Schema.PairData schemaData = XmlUtil.DeserializeXml<Schema.PairData>(contentXML);
        bool result = await keyValueService.SetPairData(user, viking, userId, pairId, schemaData);

        return Ok(result);
    }
}
