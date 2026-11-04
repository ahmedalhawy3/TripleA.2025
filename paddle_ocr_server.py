from flask import Flask, request, jsonify
from flask_cors import CORS
from paddleocr import PaddleOCR
import base64
import io
from PIL import Image
import numpy as np

app = Flask(__name__)
CORS(app)

# تهيئة PaddleOCR
ocr = PaddleOCR(use_angle_cls=True, lang='ar')

@app.route('/ocr', methods=['POST'])
def extract_text():
    try:
        data = request.json
        image_data = data.get('image')

        if not image_data:
            return jsonify({'error': 'No image data provided'}), 400

        # فك تشفير الصورة من Base64
        if image_data.startswith('data:image'):
            image_data = image_data.split(',')[1]

        image_bytes = base64.b64decode(image_data)
        image = Image.open(io.BytesIO(image_bytes))

        # تحويل الصورة إلى numpy array
        image_np = np.array(image)

        # استخراج النص
        result = ocr.ocr(image_np, cls=True)

        # تجميع النصوص
        texts = []
        if result and result[0]:
            for line in result[0]:
                if line and len(line) > 0:
                    texts.append(line[1][0])

        full_text = '\n'.join(texts)

        return jsonify({
            'success': True,
            'text': full_text,
            'lines': texts
        })

    except Exception as e:
        return jsonify({
            'success': False,
            'error': str(e)
        }), 500

if __name__ == '__main__':
    print("Starting PaddleOCR Server on http://localhost:5000")
    app.run(host='localhost', port=5000, debug=False)
