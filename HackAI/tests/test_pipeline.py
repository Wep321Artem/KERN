import json
import tempfile
import unittest
from io import BytesIO
from pathlib import Path

import pymupdf
from docx import Document
from unittest.mock import patch

import app
from gost_linter import lint
from pdf_ingest import extract_metadata, ingest, parse, parse_document


class PdfIngestTests(unittest.TestCase):
    def test_extracts_first_page_metadata_and_control_clause(self):
        metadata = extract_metadata(
            "ПРА В ИТЕЛЬСТВО КАЛИНИНГРАДСКОЙ ОБЛАСТИ\n"
            "ПОС ТА НОВЛ Е Н ИЕ\nот 12 мая 2024 г. № 123/4",
            "Контроль за исполнением настоящего постановления оставляю за собой.",
        )

        self.assertEqual(metadata["act_type"], "Постановление")
        self.assertEqual(metadata["year"], 2024)
        self.assertEqual(metadata["doc_num"], "123/4")
        self.assertEqual(metadata["authority"], "ПРА В ИТЕЛЬСТВО КАЛИНИНГРАДСКОЙ ОБЛАСТИ")
        self.assertTrue(metadata["has_control"])

    def test_extracts_metadata_from_bundled_pdf(self):
        root = Path(__file__).parent.parent / "demo_sources"
        _, _, metadata, _, error = parse_document((root, "na_p1002_2020.pdf"))

        self.assertEqual(error, "")
        self.assertEqual(metadata["act_type"], "Постановление")
        self.assertEqual(metadata["year"], 2020)
        self.assertEqual(metadata["doc_num"], "1002")
        normalized_authority = "".join(metadata["authority"].casefold().split())
        self.assertIn("правительствокалининградскойобласти", normalized_authority)

    def test_ingest_persists_block_coordinates_and_metadata(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary) / "pdfs"
            root.mkdir()
            pdf_path = root / "sample.pdf"
            with pymupdf.open() as document:
                page = document.new_page(width=400, height=400)
                page.insert_text((50, 80), "Government order No 321")
                document.save(pdf_path)

            name, pages, metadata, rows, error = parse_document((root, "sample.pdf"))
            self.assertEqual(error, "")
            self.assertEqual((name, pages), ("sample.pdf", 1))
            self.assertEqual(len(rows), 1)
            with pymupdf.open(pdf_path) as document:
                expected_bbox = list(document[0].get_text("blocks")[0][:4])
            self.assertEqual(json.loads(rows[0][2]), expected_bbox)
            self.assertEqual(len(parse((root, "sample.pdf"))), 4)

            with patch("pdf_ingest.publish_markers", return_value=1) as publish:
                saved = ingest(root, None, workers=1)
            publish.assert_called_once()
            marker = publish.call_args.args[0][0]
            self.assertEqual(saved, 1)
            self.assertEqual(marker["fileName"], "sample.pdf")
            self.assertEqual(marker["pdfPageCount"], 1)
            self.assertEqual(marker["openingLines"], "Government order No 321")


class GostLinterTests(unittest.TestCase):
    def test_uses_dataset_templates_and_returns_one_click_fixes(self):
        with tempfile.TemporaryDirectory():
            references = {
                "authority": "ПРАВИТЕЛЬСТВО КАЛИНИНГРАДСКОЙ ОБЛАСТИ",
                "act_types": ["Постановление"],
            }
            document = Document()
            document.add_paragraph("ПРАВИТЕЛЬСТВО КАЛИНИНГРАДСКОЙ ОБЛАСТИ")
            document.add_paragraph("ПОСТАНОВЛЕНИЕ")
            document.add_paragraph("Требуется ФЭО.")
            document.add_paragraph("Контроль за исполнением настоящего акта.")
            stream = BytesIO()
            document.save(stream)
            stream.seek(0)
            _, issues = lint(stream, [], references)

            issue_ids = {issue["id"] for issue in issues}
            feo = next(issue for issue in issues if issue["id"] == "missing_feo")
            self.assertNotIn("missing_authority", issue_ids)
            self.assertNotIn("missing_act_type", issue_ids)
            self.assertNotIn("missing_control_clause", issue_ids)
            self.assertEqual(feo["bad_quote"], "ФЭО")
            self.assertEqual(feo["quick_fix"], "REQUEST_FILE_UPLOAD:feo")

    def test_api_returns_verdict_score_and_quick_fix(self):
            with patch("app.search", return_value=[]), patch(
                "app.generate", return_value={"passport": {}, "ai_issues": []}
            ):
                result = app.check(file=None, attached_files=[], demo_id="demo")

            self.assertEqual(result["verdict"], "Несоответствие ГОСТу")
            self.assertEqual(result["readiness_score"], 60)
            self.assertTrue(all(issue["quick_fix"] for issue in result["combined_issues"]))

    def test_search_files_keeps_a_file_only_when_the_quote_is_in_the_index(self):
        hits = [{
            "file": "a.pdf",
            "page": 2,
            "text": "компенсация расходов на оплату жилого помещения",
            "bbox": [1, 2, 3, 4],
        }]
        model = {
            "answer": "Нашёлся акт о компенсации.",
            "files": [
                {"file": "a.pdf", "page": 2, "quote": "компенсация расходов", "reason": "про жильё"},
                {"file": "missing.pdf", "page": 1, "quote": "компенсация расходов", "reason": "такого файла нет"},
            ],
        }
        with patch("app.ready", return_value=True), patch("app.search", return_value=hits), patch(
            "app.generate", return_value=model
        ):
            result = app.find_files("компенсация расходов", 5)

        self.assertEqual(result["search_mode"], "hybrid")
        self.assertEqual(result["ai_status"], "ok")
        self.assertEqual(result["answer"], "Нашёлся акт о компенсации.")
        self.assertEqual([item["file"] for item in result["files"]], ["a.pdf"])
        self.assertEqual(result["files"][0]["pages"], [2])
        self.assertEqual(result["files"][0]["reason"], "про жильё")

    def test_search_files_returns_index_files_when_the_model_is_down(self):
        hits = [{"file": "a.pdf", "page": 1, "text": "постановление о бюджете", "bbox": [0, 0, 1, 1]}]
        with patch("app.ready", return_value=True), patch("app.search", return_value=hits), patch(
            "app.generate", return_value={}
        ):
            result = app.find_files("бюджет", 5)

        self.assertEqual(result["ai_status"], "unavailable")
        self.assertEqual(result["answer"], "")
        self.assertEqual(result["files"][0]["file"], "a.pdf")
        self.assertEqual(result["files"][0]["reason"], "")

    def test_search_files_keeps_index_files_when_the_model_rejects_all(self):
        hits = [{"file": "a.pdf", "page": 1, "text": "социальные выплаты на жильё", "bbox": [0, 0, 1, 1]}]
        with patch("app.ready", return_value=True), patch("app.search", return_value=hits), patch(
            "app.generate", return_value={"answer": "Ничего нет.", "files": []}
        ):
            result = app.find_files("жильё", 5)

        self.assertEqual(result["ai_status"], "unavailable")
        self.assertEqual(result["answer"], "")
        self.assertEqual(result["files"][0]["file"], "a.pdf")

    def test_search_files_hides_a_document_that_lacks_the_query_words(self):
        hits = [{
            "file": "na_p175_2023.pdf",
            "page": 3,
            "text": "сведений о размере заработной платы и транспортного налога",
            "bbox": [0, 0, 1, 1],
        }]
        with patch("app.ready", return_value=True), patch("app.search", return_value=hits), patch(
            "app.generate", side_effect=AssertionError("модель не должна получать чужой документ")
        ):
            result = app.find_files("Последний звонок", 5)

        self.assertEqual(result["ai_status"], "not_used")
        self.assertEqual(result["files"], [])

    def test_search_requires_a_query(self):
        with self.assertRaises(app.HTTPException) as caught:
            app.lookup(app.FileQuery(query="  "))
        self.assertEqual(caught.exception.status_code, 422)

    def test_control_clause_must_be_in_the_final_paragraph(self):
        document = Document()
        document.add_paragraph("Распоряжение")
        document.add_paragraph("Контроль за исполнением.")
        document.add_paragraph("Подпись")
        stream = BytesIO()
        document.save(stream)
        stream.seek(0)
        _, issues = lint(stream, [], {"authority": None, "act_types": []})

        control = next(issue for issue in issues if issue["id"] == "missing_control_clause")
        self.assertEqual(control["bad_quote"], "Подпись")
        self.assertIn("распоряжения", control["quick_fix"])


if __name__ == "__main__":
    unittest.main()
