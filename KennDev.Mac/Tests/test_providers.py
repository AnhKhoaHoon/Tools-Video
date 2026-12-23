import json
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "Worker"))
import movie_review
import review_ai
import review_batch
import review_script
from review_store import write


class ProviderTests(unittest.TestCase):
    def test_blank_image_key_rejected_before_analysis(self):
        with tempfile.TemporaryDirectory() as tmp:
            req = {"sources": ["test.mp4"], "minutes": 18, "provider": "codex",
                   "generateImages": True, "openaiKey": "   "}
            with self.assertRaisesRegex(ValueError, "OpenAI API"):
                movie_review.run(req, Path(tmp), [], None)

    def test_old_requests_keep_their_provider(self):
        self.assertEqual(review_ai.provider({"cloud": True}), "gemini")
        self.assertEqual(review_ai.provider({"cloud": False}), "local")
        self.assertEqual(review_ai.provider({"provider": "codex", "cloud": True}), "codex")
        with self.assertRaises(ValueError):
            review_ai.provider({"provider": "../../unknown"})

    def test_claude_batch_uses_supported_schema_and_image_encoding(self):
        schema = review_script.schema(2)
        path, payload = review_batch.create("anthropic", "", "model", "prompt", schema,
                                            lambda: [(1, b"image")], "id")
        self.assertEqual(path, "messages/batches")
        params = payload["requests"][0]["params"]
        shape = params["output_config"]["format"]["schema"]
        self.assertNotIn("maxItems", shape["properties"]["lines"])
        self.assertEqual(schema["properties"]["lines"]["maxItems"], 2)
        self.assertEqual(params["messages"][0]["content"][-1]["source"]["media_type"], "image/jpeg")
        self.assertNotIn("apiKey", json.dumps(payload))

    def test_openai_extracts_message_not_reasoning(self):
        body = {"status": "completed", "output": [{"type": "reasoning"},
                {"type": "message", "content": [{"type": "output_text", "text": '{"lines":[]}'}]}]}
        self.assertEqual(review_batch.extract("openai", {"response": {"body": body}}), {"lines": []})
        body["status"] = "incomplete"
        with self.assertRaises(ValueError):
            review_batch.extract("openai", {"response": {"body": body}})

    def test_claude_extract_rejects_truncation(self):
        msg = {"stop_reason": "end_turn", "content": [{"type": "text", "text": '{"lines":[]}'}]}
        row = {"result": {"type": "succeeded", "message": msg}}
        self.assertEqual(review_batch.extract("anthropic", row), {"lines": []})
        msg["stop_reason"] = "max_tokens"
        with self.assertRaises(ValueError):
            review_batch.extract("anthropic", row)

    def test_ambiguous_submission_and_invalid_ticket_stop_before_network(self):
        with tempfile.TemporaryDirectory() as tmp:
            for name in ("anthropic", "openai"):
                for record in ({"label": "pending"}, {"id": "../../elsewhere"}):
                    write(Path(tmp) / "batch.json", record)
                    with self.assertRaises(ValueError):
                        review_batch.batch(Path(tmp), name, {"apiKey": ""}, "", {}, None)
