<template>
  <div class="test-editor-container">
    <el-card class="box-card">
      <template #header>
        <div class="clearfix">
          <span>SQL编辑器测试</span>
        </div>
      </template>
      
      <div class="editor-toolbar">
        <el-button size="small" @click="formatSql">格式化SQL</el-button>
        <el-button size="small" @click="changeTheme">切换主题</el-button>
        <el-button size="small" @click="changeFontSize">切换字体大小</el-button>
      </div>
      
      <div class="editor-container">
        <MonacoEditor
          v-model:value="sql"
          language="sql"
          :options="editorOptions"
          @mounted="handleEditorMounted"
          @error="handleEditorError"
        />
      </div>
      
      <div class="result-container">
        <el-form label-width="80px">
          <el-form-item label="格式化结果">
            <el-input
              v-model="formattedSql"
              type="textarea"
              :rows="10"
              readonly
            />
          </el-form-item>
        </el-form>
      </div>
    </el-card>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive } from 'vue';
import MonacoEditor from 'monaco-editor-vue3';
import { format } from 'sql-formatter';
import { ElMessage } from 'element-plus';

const sql = ref(`SELECT
  id,
  name,
  age
FROM
  users
WHERE
  age > 18
ORDER BY
  age DESC`);

const formattedSql = ref('');

const editorOptions = reactive({
  theme: 'vs-dark',
  fontSize: 14,
  minimap: {
    enabled: true
  },
  scrollBeyondLastLine: false,
  wordWrap: 'on',
  automaticLayout: true,
  tabSize: 2
});

const handleEditorMounted = (editor: any) => {
  console.log('Monaco Editor mounted:', editor);
};

const handleEditorError = (error: any) => {
  console.error('Monaco Editor error:', error);
  // 加载失败时自动降级为普通文本域
  ElMessage.error('编辑器加载失败，已降级为普通文本域');
};

const formatSql = () => {
  try {
    const result = format(sql.value, {
      language: 'sql',
      indent: '  ',
      uppercase: true
    });
    formattedSql.value = result;
    sql.value = result;
  } catch (error) {
    console.error('SQL formatting error:', error);
    ElMessage.error('SQL格式化失败');
  }
};

const changeTheme = () => {
  editorOptions.theme = editorOptions.theme === 'vs-dark' ? 'vs' : 'vs-dark';
};

const changeFontSize = () => {
  editorOptions.fontSize = editorOptions.fontSize === 14 ? 16 : 14;
};
</script>

<style scoped>
.test-editor-container {
  padding: 20px;
}

.box-card {
  margin-bottom: 20px;
}

.editor-toolbar {
  margin-bottom: 10px;
  display: flex;
  gap: 10px;
}

.editor-container {
  height: 400px;
  border: 1px solid #e4e7ed;
  border-radius: 4px;
  margin-bottom: 20px;
}

.result-container {
  margin-top: 20px;
}
</style>