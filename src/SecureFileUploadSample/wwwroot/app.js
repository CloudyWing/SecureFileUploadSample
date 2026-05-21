(() => {
  const form = document.getElementById("uploadForm");
  const recordForm = document.getElementById("recordForm");
  const dropZone = document.getElementById("dropZone");
  const fileInput = document.getElementById("fileInput");
  const fileName = document.getElementById("fileName");
  const fileMeta = document.getElementById("fileMeta");
  const clearButton = document.getElementById("clearButton");
  const recordTitle = document.getElementById("recordTitle");
  const recordDescription = document.getElementById("recordDescription");
  const documentFileIds = document.getElementById("documentFileIds");
  const imageFileIds = document.getElementById("imageFileIds");
  const uploadStatus = document.getElementById("uploadStatus");
  const meterFill = document.getElementById("meterFill");
  const errorPanel = document.getElementById("errorPanel");
  const errorList = document.getElementById("errorList");
  const viewButton = document.getElementById("viewButton");
  const downloadButton = document.getElementById("downloadButton");

  const resultFields = {
    id: document.getElementById("resultId"),
    originalFileName: document.getElementById("resultOriginal"),
    storedFileName: document.getElementById("resultStored"),
    extension: document.getElementById("resultExtension"),
    length: document.getElementById("resultLength"),
    contentType: document.getElementById("resultContentType"),
    hash: document.getElementById("resultHash"),
    status: document.getElementById("resultStatus"),
    downloadCount: document.getElementById("resultDownloadCount")
  };

  const recordResultFields = {
    id: document.getElementById("recordResultId"),
    title: document.getElementById("recordResultTitle"),
    documentFileIds: document.getElementById("recordResultDocuments"),
    imageFileIds: document.getElementById("recordResultImages")
  };

  let uploadedFileId = null;
  let currentRecordId = null;
  let currentActionFileId = null;

  fileInput.addEventListener("change", () => {
    renderSelectedFile(fileInput.files[0] ?? null);
  });

  clearButton.addEventListener("click", () => {
    fileInput.value = "";
    uploadedFileId = null;
    currentRecordId = null;
    currentActionFileId = null;
    renderSelectedFile(null);
    resetResult();
    resetRecord();
    clearErrors();
    setProgress(0);
    setStatus("待命", "");
  });

  dropZone.addEventListener("dragover", event => {
    event.preventDefault();
    dropZone.classList.add("is-dragging");
  });

  dropZone.addEventListener("dragleave", () => {
    dropZone.classList.remove("is-dragging");
  });

  dropZone.addEventListener("drop", event => {
    event.preventDefault();
    dropZone.classList.remove("is-dragging");

    if (!event.dataTransfer.files.length) {
      return;
    }

    fileInput.files = event.dataTransfer.files;
    renderSelectedFile(fileInput.files[0]);
  });

  form.addEventListener("submit", event => {
    event.preventDefault();
    clearErrors();
    resetResult();

    const file = fileInput.files[0] ?? null;
    if (!file) {
      renderErrors(["請選擇檔案。"]);
      setStatus("未通過", "is-error");
      return;
    }

    const formData = new FormData();
    formData.append("file", file);
    uploadFile(formData);
  });

  recordForm.addEventListener("submit", async event => {
    event.preventDefault();
    clearErrors();
    resetRecordResult();

    const response = await fetch("/api/business-records", {
      method: "POST",
      headers: {
        "Content-Type": "application/json"
      },
      body: JSON.stringify({
        title: recordTitle.value,
        description: recordDescription.value || null,
        documentFileIds: splitIds(documentFileIds.value),
        imageFileIds: splitIds(imageFileIds.value)
      })
    });
    const payload = await parseFetchResponse(response);

    if (!response.ok) {
      setStatus("未通過", "is-error");
      renderErrors(readErrors(payload));
      return;
    }

    setStatus("已關聯", "is-success");
    renderRecordResult(payload);

    if (uploadedFileId) {
      await refreshUploadResult(uploadedFileId);
    }
  });

  viewButton.addEventListener("click", () => {
    if (!currentRecordId || !currentActionFileId) {
      return;
    }

    window.open(createFileUrl("view"), "_blank", "noopener");
  });

  downloadButton.addEventListener("click", () => {
    if (!currentRecordId || !currentActionFileId) {
      return;
    }

    window.location.href = createFileUrl("download");
  });

  function uploadFile(formData) {
    const request = new XMLHttpRequest();
    request.open("POST", "/api/uploads");
    setStatus("上傳中", "is-active");
    setProgress(0);

    request.upload.onprogress = event => {
      if (!event.lengthComputable) {
        return;
      }

      setProgress(Math.round((event.loaded / event.total) * 100));
    };

    request.onload = () => {
      const payload = parseResponse(request.responseText);

      if (request.status >= 200 && request.status < 300) {
        setProgress(100);
        setStatus("已上傳", "is-success");
        renderResult(payload);
        uploadedFileId = payload.id ?? null;
        fillReferenceInput(payload);
        return;
      }

      setStatus("未通過", "is-error");
      renderErrors(readErrors(payload));
    };

    request.onerror = () => {
      setStatus("錯誤", "is-error");
      renderErrors(["上傳失敗。"]);
    };

    request.send(formData);
  }

  function fillReferenceInput(payload) {
    const id = payload.id ?? "";
    const extension = (payload.extension ?? "").toLowerCase();

    if (extension === ".pdf" || extension === ".docx") {
      documentFileIds.value = appendId(documentFileIds.value, id);
      return;
    }

    if (extension === ".jpg" || extension === ".jpeg" || extension === ".png") {
      imageFileIds.value = appendId(imageFileIds.value, id);
    }
  }

  function renderSelectedFile(file) {
    if (!file) {
      fileName.textContent = "選擇檔案";
      fileMeta.textContent = "共用上傳入口";
      return;
    }

    fileName.textContent = file.name;
    fileMeta.textContent = `${formatBytes(file.size)} · ${file.type || "未提供 Content-Type"}`;
  }

  function renderResult(payload) {
    resultFields.id.textContent = payload.id ?? "-";
    resultFields.originalFileName.textContent = payload.originalFileName ?? "-";
    resultFields.storedFileName.textContent = payload.storedFileName ?? "-";
    resultFields.extension.textContent = payload.extension || "-";
    resultFields.length.textContent = formatBytes(payload.length ?? 0);
    resultFields.contentType.textContent = payload.contentType ?? "-";
    resultFields.hash.textContent = formatHash(payload);
    resultFields.status.textContent = formatStatus(payload.status);
    resultFields.downloadCount.textContent = String(payload.downloadCount ?? 0);
  }

  function renderRecordResult(payload) {
    currentRecordId = payload.id ?? null;
    currentActionFileId = [...(payload.documentFileIds ?? []), ...(payload.imageFileIds ?? [])][0] ?? null;
    recordResultFields.id.textContent = payload.id ?? "-";
    recordResultFields.title.textContent = payload.title ?? "-";
    recordResultFields.documentFileIds.textContent = (payload.documentFileIds ?? []).join(", ") || "-";
    recordResultFields.imageFileIds.textContent = (payload.imageFileIds ?? []).join(", ") || "-";
    viewButton.disabled = !currentRecordId || !currentActionFileId;
    downloadButton.disabled = !currentRecordId || !currentActionFileId;
  }

  function resetResult() {
    Object.values(resultFields).forEach(element => {
      element.textContent = "-";
    });
  }

  function resetRecord() {
    documentFileIds.value = "";
    imageFileIds.value = "";
    resetRecordResult();
  }

  function resetRecordResult() {
    currentRecordId = null;
    currentActionFileId = null;
    Object.values(recordResultFields).forEach(element => {
      element.textContent = "-";
    });
    viewButton.disabled = true;
    downloadButton.disabled = true;
  }

  async function refreshUploadResult(id) {
    const response = await fetch(`/api/uploads/${encodeURIComponent(id)}`);

    if (!response.ok) {
      return;
    }

    renderResult(await response.json());
  }

  function renderErrors(errors) {
    errorList.replaceChildren();

    errors.forEach(error => {
      const item = document.createElement("li");
      item.textContent = error;
      errorList.append(item);
    });

    errorPanel.hidden = false;
  }

  function clearErrors() {
    errorPanel.hidden = true;
    errorList.replaceChildren();
  }

  function readErrors(payload) {
    if (!payload || !payload.errors) {
      return ["請求未通過驗證。"];
    }

    return Object.values(payload.errors).flat();
  }

  function parseResponse(text) {
    if (!text) {
      return {};
    }

    try {
      return JSON.parse(text);
    } catch {
      return {};
    }
  }

  async function parseFetchResponse(response) {
    const text = await response.text();
    return parseResponse(text);
  }

  function setProgress(value) {
    meterFill.style.width = `${value}%`;
  }

  function setStatus(text, stateClass) {
    uploadStatus.textContent = text;
    uploadStatus.classList.remove("is-active", "is-success", "is-error");

    if (stateClass) {
      uploadStatus.classList.add(stateClass);
    }
  }

  function formatBytes(value) {
    if (value < 1024) {
      return `${value} B`;
    }

    if (value < 1024 * 1024) {
      return `${(value / 1024).toFixed(1)} KB`;
    }

    return `${(value / (1024 * 1024)).toFixed(1)} MB`;
  }

  function formatHash(payload) {
    if (!payload.hashAlgorithm || !payload.hashValue) {
      return "-";
    }

    return `${payload.hashAlgorithm}: ${payload.hashValue}`;
  }

  function formatStatus(status) {
    const map = {
      Pending: "待關聯",
      Attached: "已關聯",
      Deleted: "已刪除"
    };

    return map[status] ?? status ?? "-";
  }

  function splitIds(value) {
    return value
      .split(",")
      .map(item => item.trim())
      .filter(Boolean);
  }

  function appendId(value, id) {
    const ids = splitIds(value);
    if (!ids.includes(id)) {
      ids.push(id);
    }

    return ids.join(", ");
  }

  function createFileUrl(action) {
    return `/api/business-records/${encodeURIComponent(currentRecordId)}/files/`
      + `${encodeURIComponent(currentActionFileId)}/${action}`;
  }
})();
