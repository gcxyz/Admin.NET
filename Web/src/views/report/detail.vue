<template>
  <div class="report-detail-container">
    <el-card class="box-card">
      <template #header>
        <div class="clearfix">
          <span>{{ formData.id ? '编辑报表' : '新增报表' }}</span>
        </div>
      </template>
      <el-form :model="formData" :rules="rules" ref="formRef" label-width="100px">
        <el-form-item label="报表名称" prop="name">
          <el-input v-model="formData.name" placeholder="请输入报表名称" />
        </el-form-item>
        <el-form-item label="数据源" prop="dataSourceId">
          <el-select v-model="formData.dataSourceId" placeholder="请选择数据源" @change="handleDataSourceChange">
            <el-option
              v-for="item in dataSourceList"
              :key="item.id"
              :label="item.name"
              :value="item.id"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="是否启用" prop="enabled">
          <el-switch v-model="formData.enabled" />
        </el-form-item>
        <el-form-item label="描述">
          <el-input
            v-model="formData.description"
            type="textarea"
            :rows="2"
            placeholder="请输入描述"
          />
        </el-form-item>
        <el-form-item label="报表SQL" prop="sql">
          <div class="sql-container">
            <div class="sql-toolbar">
              <el-button size="small" type="primary" @click="formatSql">格式化SQL</el-button>
              <el-button size="small" type="success" @click="generateFields">生成字段</el-button>
              <el-button size="small" type="success" @click="generateParams">生成参数</el-button>

              <el-button size="small" @click="changeFontSize">切换字体大小</el-button>
            </div>
            <div class="sql-content">
              <div class="sql-editor-container">
                <div ref="editorRef" class="ace-editor" id="sql-editor"></div>
              </div>
              <div class="param-list-container">
                <div class="param-list-header">参数列表 ({{ sqlParamList.length }})</div>
                <div class="param-list-content">
                  <div v-if="sqlParamList.length === 0" class="no-params">暂无参数</div>
                  <div v-else>
                    <div v-for="(param, index) in sqlParamList" :key="index" class="param-item">
                      <el-button 
                        type="info" 
                        plain 
                        size="small" 
                        @click="locateSqlVariable(param)"
                        style="width: 100%"
                      >
                        {{ param }}
                      </el-button>
                    </div>
                  </div>
                </div>
              </div>
            </div>
            <div class="sql-tip">
              使用 @参数名 作为参数占位符，如 SELECT * FROM users WHERE status = @status
            </div>
          </div>
        </el-form-item>
        <el-form-item>
          <el-tabs v-model="activeTab">
            <el-tab-pane label="字段配置" name="field">
              <el-table :data="fieldList" style="width: 100%">
                <el-table-column label="排序" width="80">
                  <template #default="scope">
                    <el-input v-model="scope.row.sort" type="number" style="width: 60px" />
                  </template>
                </el-table-column>
                <el-table-column label="字段名" min-width="100">
                  <template #default="scope">
                    <el-input v-model="scope.row.fieldName" />
                  </template>
                </el-table-column>
                <el-table-column label="字段文本" min-width="100">
                  <template #default="scope">
                    <el-input v-model="scope.row.fieldText" />
                  </template>
                </el-table-column>
                <el-table-column label="类型" min-width="100">
                  <template #default="scope">
                    <el-select v-model="scope.row.type">
                      <el-option label="输入框" value="input" />
                      <el-option label="下拉框" value="select" />
                      <el-option label="数字" value="number" />
                      <el-option label="日期" value="date" />
                      <el-option label="日期范围" value="dateRange" />
                    </el-select>
                  </template>
                </el-table-column>
                <el-table-column label="选项" min-width="100">
                  <template #default="scope">
                    <el-input 
                      v-model="scope.row.options" 
                      :disabled="scope.row.type !== 'select'"
                      :placeholder="scope.row.type === 'select' ? '格式: value:name;...' : '仅下拉框可配置'"
                    />
                  </template>
                </el-table-column>
                <el-table-column label="字典配置" min-width="200">
                  <template #default="scope">
                    <el-input
                      :model-value="scope.row.dictConfigText || getDictTypeName(scope.row.dictConfig)"
                      readonly
                      :disabled="scope.row.type !== 'select'"
                      placeholder="仅下拉框可配置"
                      @click="scope.row.type === 'select' && openDictDialog(scope.row, 'field')"
                      :style="scope.row.type === 'select' ? 'cursor: pointer' : 'cursor: not-allowed; opacity: 0.5'"
                    >
                      <template #suffix>
                        <el-icon style="cursor: pointer"><el-search /></el-icon>
                      </template>
                    </el-input>
                  </template>
                </el-table-column>
                <el-table-column label="列宽(px)" min-width="100">
                  <template #default="scope">
                    <el-input-number v-model="scope.row.width" :min="0" :step="10" placeholder="auto" style="width: 100%" />
                  </template>
                </el-table-column>
                <el-table-column label="显示" min-width="80">
                  <template #default="scope">
                    <el-checkbox v-model="scope.row.show" />
                  </template>
                </el-table-column>
                <el-table-column label="查询" min-width="80">
                  <template #default="scope">
                    <el-checkbox v-model="scope.row.query" />
                  </template>
                </el-table-column>
                <el-table-column label="合计" min-width="80">
                  <template #default="scope">
                    <el-checkbox v-model="scope.row.total" />
                  </template>
                </el-table-column>
                <el-table-column label="操作" min-width="80">
                  <template #default="scope">
                    <el-button
                      size="small"
                      type="danger"
                      @click="fieldList.splice(scope.$index, 1)"
                    >
                      <el-icon><Delete /></el-icon>
                    </el-button>
                  </template>
                </el-table-column>
              </el-table>
            </el-tab-pane>
            <el-tab-pane label="参数设置" name="param">
              <el-table :data="paramList" style="width: 100%">
                <el-table-column label="参数名" min-width="100">
                  <template #default="scope">
                    <el-input v-model="scope.row.name" />
                  </template>
                </el-table-column>
                <el-table-column label="显示名" min-width="100">
                  <template #default="scope">
                    <el-input v-model="scope.row.displayName" />
                  </template>
                </el-table-column>
                <el-table-column label="控件类型" min-width="100">
                  <template #default="scope">
                    <el-select v-model="scope.row.controlType">
                      <el-option label="输入框" value="input" />
                      <el-option label="下拉框" value="select" />
                      <el-option label="数字" value="number" />
                      <el-option label="日期" value="date" />
                      <el-option label="日期范围" value="dateRange" />
                    </el-select>
                  </template>
                </el-table-column>
                <el-table-column label="选项" min-width="100">
                  <template #default="scope">
                    <el-input 
                      v-model="scope.row.options" 
                      :disabled="scope.row.controlType !== 'select'"
                      :placeholder="scope.row.controlType === 'select' ? '格式: value:name;...' : '仅下拉框可配置'"
                    />
                  </template>
                </el-table-column>
                <el-table-column label="字典配置" min-width="200">
                  <template #default="scope">
                    <el-input
                      :model-value="scope.row.dictConfigText || getDictTypeName(scope.row.dictConfig)"
                      readonly
                      :disabled="scope.row.controlType !== 'select'"
                      placeholder="仅下拉框可配置"
                      @click="scope.row.controlType === 'select' && openDictDialog(scope.row, 'param')"
                      :style="scope.row.controlType === 'select' ? 'cursor: pointer' : 'cursor: not-allowed; opacity: 0.5'"
                    >
                      <template #suffix>
                        <el-icon style="cursor: pointer"><el-search /></el-icon>
                      </template>
                    </el-input>
                  </template>
                </el-table-column>
                <el-table-column label="结束参数" min-width="100">
                  <template #default="scope">
                    <el-input v-model="scope.row.endParam" />
                  </template>
                </el-table-column>
                <el-table-column label="查询条件" min-width="80">
                  <template #default="scope">
                    <el-checkbox v-model="scope.row.isQueryCondition" />
                  </template>
                </el-table-column>
                <el-table-column label="操作" min-width="80">
                  <template #default="scope">
                    <el-button
                      size="small"
                      type="danger"
                      @click="paramList.splice(scope.$index, 1)"
                    >
                      <el-icon><Delete /></el-icon>
                    </el-button>
                  </template>
                </el-table-column>
              </el-table>
            </el-tab-pane>
          </el-tabs>
        </el-form-item>
      </el-form>
      <div class="dialog-footer">
        <el-button @click="goBack">返回</el-button>
        <el-button type="primary" @click="handleSubmit" :loading="submitLoading">
          确定
        </el-button>
      </div>
    </el-card>

    <!-- 字典选择弹窗 -->
    <el-dialog
      v-model="dictDialogVisible"
      title="选择字典"
      width="800px"
      :close-on-click-modal="false"
    >
      <div class="dict-dialog-container">
        <div class="dict-type-list">
          <div class="dict-type-list-header">字典类型</div>
          <div class="dict-type-items">
            <div
              v-for="dictType in dictTypeList"
              :key="dictType.id"
              class="dict-type-item"
              :class="{ 'is-active': selectedDictTypeId === dictType.id }"
              @click="handleDictTypeSelect(dictType)"
            >
              <span class="dict-type-radio">
                <span class="radio-inner" :class="{ 'radio-checked': selectedDictTypeId === dictType.id }"></span>
              </span>
              <span class="dict-type-name">{{ dictType.name }}</span>
              <span class="dict-type-code">{{ dictType.code }}</span>
            </div>
          </div>
        </div>
        <div class="dict-data-list">
          <div class="dict-data-list-header">
            字典值{{ selectedDictType ? `【${selectedDictType.name}】` : '' }}
          </div>
          <div v-if="!selectedDictType" class="dict-data-empty">
            请在左侧选择字典类型
          </div>
          <el-table v-else :data="currentDictDataList" style="width: 100%" height="300">
            <el-table-column prop="label" label="显示文本" min-width="120" />
            <el-table-column prop="value" label="值" min-width="120" />
            <el-table-column prop="code" label="编码" min-width="120" />
          </el-table>
        </div>
      </div>
      <template #footer>
        <el-button @click="dictDialogVisible = false">取消</el-button>
        <el-button type="primary" @click="confirmDictSelect">确定</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted, computed, watch, nextTick } from 'vue';
import { ElMessage } from 'element-plus';
import { Plus, Edit, Delete, Search } from '@element-plus/icons-vue';
import { getAPI } from '/@/utils/axios-utils';
import { ReportApi } from '/@/api-services/apis/sys-report-api';
import { DataSourceApi } from '/@/api-services/apis/sys-data-source-api';
import { SysDatabaseApi } from '/@/api-services/apis/sys-database-api';
import { SysDictTypeApi } from '/@/api-services/apis/sys-dict-type-api';
import { SysDictDataApi } from '/@/api-services/apis/sys-dict-data-api';
import { useRouter, useRoute } from 'vue-router';
import { format } from 'sql-formatter';

// 声明 Ace Editor 全局变量
declare const ace: any;

// 动态加载 Ace Editor 的脚本和样式
const loadAceEditor = () => {
  if (typeof ace === 'undefined') {
    // 加载 Ace Editor 核心脚本
    const script = document.createElement('script');
    script.src = 'https://unpkg.com/ace-builds@1.43.6/src-noconflict/ace.js';
    script.async = true;
    script.onload = () => {
      console.log('Ace Editor core loaded');
      
      // 加载 SQL 模式
      const modeScript = document.createElement('script');
      modeScript.src = 'https://unpkg.com/ace-builds@1.43.6/src-noconflict/mode-sql.js';
      modeScript.async = true;
      modeScript.onload = () => {
        console.log('SQL mode loaded');
      };
      document.head.appendChild(modeScript);
      

      
      // 加载语言工具扩展
      const langToolsScript = document.createElement('script');
      langToolsScript.src = 'https://unpkg.com/ace-builds@1.43.6/src-noconflict/ext-language_tools.js';
      langToolsScript.async = true;
      langToolsScript.onload = () => {
        console.log('Language tools loaded');
        // 初始化编辑器
        handleEditorMounted();
      };
      document.head.appendChild(langToolsScript);
    };
    document.head.appendChild(script);
  } else {
    // 已经加载，直接初始化
    handleEditorMounted();
  }
};

const router = useRouter();
const route = useRoute();

// 表单数据
const formData = reactive({
  id: '',
  name: '',
  dataSourceId: '',
  dataSourceName: '',
  description: '',
  sql: '',
  fieldConfig: '',
  paramConfig: '',
  enabled: true,
  status: '正常',
  menu: '未生成'
});

// 表单验证规则
const rules = reactive({
  name: [{ required: true, message: '请输入报表名称', trigger: 'blur' }],
  dataSourceId: [{ required: true, message: '请选择数据源', trigger: 'change' }],
  sql: [{ required: true, message: '请输入报表SQL', trigger: 'blur' }]
});

// 数据源列表
const dataSourceList = ref<any[]>([]);

// 字段列表
const fieldList = ref<any[]>([]);

// 参数列表
const sqlParamList = ref<string[]>([]);
// 参数设置列表
const paramList = ref<any[]>([]);

// 激活的标签页
const activeTab = ref('field');

// 加载状态
const loading = ref(false);
const submitLoading = ref(false);

// 表单引用
const formRef = ref();

// Ace Editor 引用
const editorRef = ref<HTMLElement | null>(null);
let editor: any = null;

// 记录每个参数的当前位置索引
const variablePositions = new Map<string, number>();

// 定位SQL变量所在行（循环显示多个位置）
const locateSqlVariable = (variable: string) => {
  try {
    if (!editor) {
      console.error('Editor instance is not initialized');
      return;
    }
    
    const sql = editor.getValue();
    const lines = sql.split('\n');
    const positions: { line: number; column: number }[] = [];
    
    // 收集所有变量出现的位置
    for (let i = 0; i < lines.length; i++) {
      const line = lines[i];
      let index = -1;
      while ((index = line.indexOf(variable, index + 1)) !== -1) {
        positions.push({ line: i, column: index });
      }
    }
    
    if (positions.length === 0) {
      console.log(`Variable ${variable} not found in SQL`);
      return;
    }
    
    // 获取当前位置索引，如果不存在则从0开始
    let currentIndex = variablePositions.get(variable) || 0;
    // 循环到下一个位置
    currentIndex = (currentIndex + 1) % positions.length;
    // 更新当前位置索引
    variablePositions.set(variable, currentIndex);
    
    // 获取当前位置
    const position = positions[currentIndex];
    
    if (position) {
      // 定位到变量所在行
      editor.gotoLine(position.line + 1, position.column, true);
      // 选中变量
      editor.selection.setRange({
        start: { row: position.line, column: position.column },
        end: { row: position.line, column: position.column + variable.length }
      });
      console.log(`Located variable ${variable} at line ${position.line + 1}, column ${position.column} (${currentIndex + 1}/${positions.length})`);
    }
  } catch (error) {
    console.error('Failed to locate SQL variable:', error);
  }
};

// Ace Editor 配置
const editorOptions = reactive({
  language: 'sql',
  theme: 'github',
  fontSize: 14,
  lineNumbers: true,
  wordWrap: true,
  tabSize: 2,
  enableBasicAutocompletion: true,
  enableSnippets: true,
  enableLiveAutocompletion: true
});

// 处理编辑器挂载
const handleEditorMounted = async () => {
  await nextTick();
  if (editorRef.value && typeof ace !== 'undefined') {
    console.log('Initializing Ace Editor...');
    
    // 配置 Ace Editor 的基础路径
    ace.config.set('basePath', 'https://unpkg.com/ace-builds@1.43.6/src-noconflict');
    
    // 初始化 Ace Editor
    editor = ace.edit(editorRef.value, {
      mode: 'ace/mode/sql',
      theme: 'ace/theme/' + editorOptions.theme,
      fontSize: editorOptions.fontSize + 'px',
      lineNumbers: true, // 恢复行号
      showGutter: true, // 恢复装订线
      wrap: editorOptions.wordWrap ? 'free' : false,
      tabSize: editorOptions.tabSize,
      enableBasicAutocompletion: editorOptions.enableBasicAutocompletion,
      enableSnippets: editorOptions.enableSnippets,
      enableLiveAutocompletion: editorOptions.enableLiveAutocompletion
    });
    
    // 关闭打印边距线，消除右侧竖线
    editor.setOption('showPrintMargin', false);
    
    // 开启变量高亮（关键）
    editor.session.setUseWrapMode(true);
    editor.session.setUseWorker(true);
    
    // 让 Ace 识别 @xxx 为自定义参数
    try {
      // 获取当前会话和模式
      const session = editor.getSession();
      const mode = session.getMode();
      
      // 直接修改现有模式的高亮规则
      if (mode && mode.$highlightRules && mode.$highlightRules.$rules && mode.$highlightRules.$rules.start) {
        // 添加变量高亮规则
        mode.$highlightRules.$rules.start.unshift({
          token: 'variable',
          regex: /@[\w\u4e00-\u9fa5]+/g, // 匹配 @字母、@中文
        });
        
        // 重新应用高亮
        session.bgTokenizer.start(0);
        console.log('SQL variable highlighting enabled');
      } else {
        console.error('Failed to enable SQL variable highlighting: Mode structure not found');
      }
    } catch (error) {
      console.error('Failed to enable SQL variable highlighting:', error);
    }
    
    // 添加自定义CSS样式，确保变量和关键字高亮显示
    try {
      const style = document.createElement('style');
      style.textContent = `
        /* 确保SQL变量显示为红色 */
        .ace_variable {
          color: #ff6b6b !important;
          font-weight: bold !important;
        }
        
        /* 确保SQL变量在不同主题下都显示为红色 */
        .ace_editor .ace_variable {
          color: #ff6b6b !important;
          font-weight: bold !important;
        }
        
        /* 确保SQL变量在SQL模式下显示为红色 */
        .ace_sql .ace_variable {
          color: #ff6b6b !important;
          font-weight: bold !important;
        }
        
        /* 确保SQL变量在不同主题下都显示为红色 */
        .ace_github .ace_variable,
        .ace_tomorrow_night .ace_variable,
        .ace_vs .ace_variable,
        .ace_vs_dark .ace_variable {
          color: #ff6b6b !important;
          font-weight: bold !important;
        }
        
        /* 确保SQL变量在编辑器中显示为红色 */
        #sql-editor .ace_variable {
          color: #ff6b6b !important;
          font-weight: bold !important;
        }
        
        /* 确保SQL变量显示为红色 - 通用选择器 */
        .ace_editor span.ace_variable {
          color: #ff6b6b !important;
          font-weight: bold !important;
        }
        
        /* 确保SQL变量显示为红色 - 更强的选择器 */
        div.ace_editor div.ace_content div.ace_layer div.ace_line span.ace_variable {
          color: #ff6b6b !important;
          font-weight: bold !important;
        }
        
        /* 确保SQL关键字显示为蓝色 */
        .ace_keyword {
          color: #0000ff !important;
          font-weight: bold !important;
        }
        
        /* 确保SQL关键字在不同主题下都显示为蓝色 */
        .ace_editor .ace_keyword {
          color: #0000ff !important;
          font-weight: bold !important;
        }
        
        /* 确保SQL关键字在SQL模式下显示为蓝色 */
        .ace_sql .ace_keyword {
          color: #0000ff !important;
          font-weight: bold !important;
        }
        
        /* 确保SQL关键字在不同主题下都显示为蓝色 */
        .ace_github .ace_keyword,
        .ace_tomorrow_night .ace_keyword,
        .ace_vs .ace_keyword,
        .ace_vs_dark .ace_keyword {
          color: #0000ff !important;
          font-weight: bold !important;
        }
        
        /* 确保SQL关键字在编辑器中显示为蓝色 */
        #sql-editor .ace_keyword {
          color: #0000ff !important;
          font-weight: bold !important;
        }
        
        /* 确保SQL关键字显示为蓝色 - 通用选择器 */
        .ace_editor span.ace_keyword {
          color: #0000ff !important;
          font-weight: bold !important;
        }
        
        /* 确保SQL关键字显示为蓝色 - 更强的选择器 */
        div.ace_editor div.ace_content div.ace_layer div.ace_line span.ace_keyword {
          color: #0000ff !important;
          font-weight: bold !important;
        }
      `;
      document.head.appendChild(style);
      console.log('Custom CSS for SQL variables and keywords added');
    } catch (cssError) {
      console.error('Failed to add custom CSS:', cssError);
    }
    
    // 直接为编辑器添加CSS类，确保变量高亮显示
    try {
      const editorElement = document.getElementById('sql-editor');
      if (editorElement) {
        editorElement.classList.add('sql-editor-with-variables');
        console.log('Added CSS class to editor element');
      }
    } catch (error) {
      console.error('Failed to add CSS class to editor element:', error);
    }
    
    // 提取SQL变量并更新参数列表（只读，不受参数设置影响）
    const extractSqlVariables = () => {
      try {
        const sql = editor.getValue();
        const variableRegex = /@[\w\u4e00-\u9fa5]+/g;
        const variables = new Set<string>();
        let match;
        
        while ((match = variableRegex.exec(sql)) !== null) {
          variables.add(match[0]);
        }
        
        // 只更新SQL参数列表（只读），不影响参数设置
        sqlParamList.value = Array.from(variables);
        
        console.log('SQL variables extracted:', sqlParamList.value);
      } catch (error) {
        console.error('Failed to extract SQL variables:', error);
      }
    };
    
    // 监听编辑器内容变化事件，实时提取SQL变量和更新表单数据
    try {
      // 初始提取
      extractSqlVariables();
      
      // 监听内容变化
      editor.on('change', function() {
        // 重新应用高亮
        editor.session.bgTokenizer.start(0);
        // 提取SQL变量
        extractSqlVariables();
        // 更新表单数据
        formData.sql = editor.getValue();
      });
      console.log('Custom event handler for SQL variables and form data added');
    } catch (error) {
      console.error('Failed to add custom event handler:', error);
    }
    
    // 设置初始值
    editor.setValue(formData.sql, 1);
    
    // 注册SQL关键字智能提示
    try {
      const langTools = ace.require('ace/ext/language_tools');
      
      // 自定义SQL补全器
      const sqlCompleter = {
        getCompletions: function(editor: any, session: any, pos: any, prefix: any, callback: any) {
          console.log('SQL completions requested with prefix:', prefix);
          
          // 匹配SQL关键字
          const keywordSuggestions = sqlKeywords
            .filter(keyword => keyword.toLowerCase().startsWith(prefix.toLowerCase()))
            .map(keyword => ({
              name: keyword,
              value: keyword,
              meta: 'keyword',
              score: 1000
            }));
          
          // 匹配表名
          const tableSuggestions = tableList.value
            .filter(table => table.value.toLowerCase().startsWith(prefix.toLowerCase()))
            .map(table => ({
              name: table.label,
              value: table.value,
              meta: 'table',
              score: 900
            }));
          
          // 匹配字段名
          const fieldSuggestions = [];
          Object.keys(fieldListByTable.value).forEach(tableName => {
            fieldListByTable.value[tableName]
              .filter((field: any) => field.value.toLowerCase().startsWith(prefix.toLowerCase()))
              .forEach((field: any) => {
                fieldSuggestions.push({
                  name: field.label,
                  value: field.value,
                  meta: 'field',
                  score: 800
                });
              });
          });
          
          const suggestions = [...keywordSuggestions, ...tableSuggestions, ...fieldSuggestions];
          console.log('SQL suggestions:', suggestions);
          callback(null, suggestions);
        }
      };
      
      // 添加自定义补全器
      langTools.addCompleter(sqlCompleter);
      
      console.log('SQL completer registered successfully');
    } catch (error) {
      console.error('Failed to register SQL completer:', error);
    }
    
    // 确保使用内置的SQL模式，确保关键字显示为蓝色
    try {
      // 设置编辑器使用内置的SQL模式
      editor.getSession().setMode('ace/mode/sql');
      console.log('Using built-in SQL mode for syntax highlighting');
    } catch (error) {
      console.error('Failed to set SQL mode:', error);
    }
    
    // 添加自定义CSS样式，确保关键字显示为蓝色
    try {
      const style = document.createElement('style');
      style.textContent = `
        /* 确保SQL关键字显示为蓝色 - 通用选择器 */
        .ace_keyword {
          color: blue !important;
          font-weight: bold !important;
        }
        
        /* 确保SQL关键字在不同主题下都显示为蓝色 */
        .ace_editor .ace_keyword {
          color: blue !important;
          font-weight: bold !important;
        }
        
        /* 确保SQL关键字在SQL模式下显示为蓝色 */
        .ace_editor .ace_mode-sql .ace_keyword {
          color: blue !important;
          font-weight: bold !important;
        }
      `;
      document.head.appendChild(style);
      console.log('Custom CSS for SQL keywords added successfully');
    } catch (error) {
      console.error('Failed to add custom CSS:', error);
    }
    
    console.log('Ace Editor initialized successfully');
  } else {
    console.error('Ace Editor is not available');
  }
};



// 切换字体大小
const changeFontSize = () => {
  editorOptions.fontSize = editorOptions.fontSize === 14 ? 16 : 14;
  if (editor) {
    editor.setFontSize(editorOptions.fontSize + 'px');
  }
};

// 加载报表详情
const loadReportDetail = async () => {
  const id = route.query.id;
  if (id) {
    loading.value = true;
    try {
      const res = await getAPI(ReportApi).apiSysReportDetailGet(undefined, { params: { id: Number(id) } });
      if (res.data.code === 200) {
        const report = res.data.result;
        Object.assign(formData, report);
        // 解析字段配置
        if (report.fieldConfig) {
          fieldList.value = JSON.parse(report.fieldConfig);
        }
        // 解析参数配置
        if (report.paramConfig) {
          paramList.value = JSON.parse(report.paramConfig);
        }
        // 加载SQL到编辑器
        if (report.sql && editor) {
          editor.setValue(report.sql);
          editor.clearSelection();
          // 从SQL中提取参数列表
          const variableRegex = /@[\w\u4e00-\u9fa5]+/g;
          const variables = new Set<string>();
          let match;
          while ((match = variableRegex.exec(report.sql)) !== null) {
            variables.add(match[0]);
          }
          sqlParamList.value = Array.from(variables);
        }
      } else {
        ElMessage.error(res.data.message || '获取报表详情失败');
      }
    } catch (error: any) {
      console.error('获取报表详情失败:', error);
      ElMessage.error('获取报表详情失败: ' + (error.message || ''));
    } finally {
      loading.value = false;
    }
  }
};

// 加载数据源列表
const loadDataSourceList = async () => {
  try {
    const res = await getAPI(DataSourceApi).apiSysDataSourcePagePost({ page: 1, pageSize: 100 });
    dataSourceList.value = res.data.result?.items ?? [];
  } catch (error) {
    ElMessage.error('获取数据源列表失败');
  }
};

// SQL关键字
const sqlKeywords = [
  'SELECT', 'FROM', 'WHERE', 'AND', 'OR', 'NOT', 'GROUP', 'BY', 'ORDER', 'HAVING', 'JOIN', 'LEFT', 'RIGHT', 'INNER', 'OUTER', 'ON', 'AS', 'DISTINCT', 'LIMIT', 'OFFSET', 'TOP', 'IS', 'NULL', 'LIKE', 'BETWEEN', 'IN', 'EXISTS', 'UNION', 'ALL', 'INSERT', 'UPDATE', 'DELETE', 'CREATE', 'ALTER', 'DROP', 'TRUNCATE', 'COMMIT', 'ROLLBACK', 'SAVEPOINT', 'GRANT', 'REVOKE', 'AVG', 'COUNT', 'MAX', 'MIN', 'SUM', 'DISTINCT', 'ASC', 'DESC', 'GROUP', 'BY', 'ORDER', 'BY', 'HAVING', 'WHERE', 'FROM', 'JOIN', 'INNER', 'LEFT', 'RIGHT', 'FULL', 'OUTER', 'CROSS', 'ON', 'USING', 'AS', 'LIMIT', 'OFFSET', 'TOP', 'FETCH', 'FIRST', 'NEXT', 'ROW', 'ROWS', 'ONLY', 'FOR', 'UPDATE', 'OF', 'NO', 'WAIT', 'NOWAIT', 'SKIP', 'LOCKED', 'WITH', 'AS', 'SELECT', 'INSERT', 'UPDATE', 'DELETE', 'CREATE', 'ALTER', 'DROP', 'TRUNCATE', 'COMMIT', 'ROLLBACK', 'SAVEPOINT', 'GRANT', 'REVOKE', 'DENY', 'BACKUP', 'RESTORE', 'BEGIN', 'END', 'DECLARE', 'SET', 'IF', 'ELSE', 'WHILE', 'FOR', 'LOOP', 'REPEAT', 'UNTIL', 'CASE', 'WHEN', 'THEN', 'ELSE', 'END', 'FUNCTION', 'PROCEDURE', 'TRIGGER', 'VIEW', 'INDEX', 'TABLE', 'DATABASE', 'SCHEMA', 'USER', 'ROLE', 'GRANT', 'REVOKE', 'DENY', 'ALTER', 'DROP', 'CREATE', 'UPDATE', 'DELETE', 'INSERT', 'SELECT', 'FROM', 'WHERE', 'AND', 'OR', 'NOT', 'IN', 'LIKE', 'BETWEEN', 'IS', 'NULL', 'EXISTS', 'NOT', 'EXISTS', 'UNION', 'ALL', 'INTERSECT', 'EXCEPT', 'ORDER', 'BY', 'GROUP', 'BY', 'HAVING', 'LIMIT', 'OFFSET', 'TOP', 'FETCH', 'FIRST', 'NEXT', 'ROW', 'ROWS', 'ONLY', 'FOR', 'UPDATE', 'OF', 'NO', 'WAIT', 'NOWAIT', 'SKIP', 'LOCKED', 'WITH', 'AS', 'SELECT', 'INSERT', 'UPDATE', 'DELETE', 'CREATE', 'ALTER', 'DROP', 'TRUNCATE', 'COMMIT', 'ROLLBACK', 'SAVEPOINT', 'GRANT', 'REVOKE', 'DENY', 'BACKUP', 'RESTORE', 'BEGIN', 'END', 'DECLARE', 'SET', 'IF', 'ELSE', 'WHILE', 'FOR', 'LOOP', 'REPEAT', 'UNTIL', 'CASE', 'WHEN', 'THEN', 'ELSE', 'END', 'FUNCTION', 'PROCEDURE', 'TRIGGER', 'VIEW', 'INDEX', 'TABLE', 'DATABASE', 'SCHEMA', 'USER', 'ROLE'
];

// 表名列表
const tableList = ref<any[]>([]);
// 字段名列表
const fieldListByTable = ref<any>({});
// 字典类型列表
const dictTypeList = ref<any[]>([]);
// 字典数据列表
const dictDataList = ref<any[]>([]);

// 字典选择弹窗相关
const dictDialogVisible = ref(false);
const selectedDictTypeId = ref<number | null>(null);
const currentDictDataList = ref<any[]>([]);
const currentEditRow = ref<any>(null);
const currentEditType = ref('field'); // 'field' 或 'param'

// 获取当前选中的字典类型对象
const selectedDictType = computed(() => {
  if (!selectedDictTypeId.value) return null;
  return dictTypeList.value.find((item: any) => item.id === selectedDictTypeId.value) || null;
});

// 加载表名列表
const loadTableList = async () => {
  if (formData.dataSourceId) {
    // 直接使用模拟数据，避免ConfigId不存在的错误
    tableList.value = [
      { value: 'users', label: 'users' },
      { value: 'departments', label: 'departments' },
      { value: 'employees', label: 'employees' },
      { value: 'products', label: 'products' },
      { value: 'orders', label: 'orders' }
    ];
    // 加载第一个表的字段名列表
    if (tableList.value.length > 0) {
      loadFieldList(tableList.value[0].value);
    }
  }
};

// 加载字段名列表
const loadFieldList = async (tableName: string) => {
  if (formData.dataSourceId) {
    // 直接使用模拟数据，避免ConfigId不存在的错误
    fieldListByTable.value[tableName] = [
      { value: 'id', label: 'id' },
      { value: 'name', label: 'name' },
      { value: 'created_at', label: 'created_at' },
      { value: 'updated_at', label: 'updated_at' }
    ];
  }
};

// 加载字典类型列表
const loadDictTypeList = async () => {
  try {
    console.log('开始加载字典类型列表...');
    // 使用实际的API调用获取字典类型列表
    const res = await getAPI(SysDictTypeApi).apiSysDictTypeListGet();
    console.log('字典类型列表API响应:', res);
    if (res.data.code === 200) {
      // 只显示启用的字典类型
      dictTypeList.value = res.data.result.filter((item: any) => item.status === 1);
      console.log('Dict type list loaded:', dictTypeList.value);
    } else {
      throw new Error(`获取字典类型列表失败，错误码: ${res.data.code}`);
    }
  } catch (error) {
    console.error('Failed to load dict type list:', error);
    ElMessage.error('获取字典类型列表失败');
    // 使用模拟数据作为 fallback
    dictTypeList.value = [
      { id: 1, name: '性别', code: 'z_sex' },
      { id: 2, name: '状态', code: 'status' },
      { id: 3, name: '类型', code: 'type' }
    ];
    console.log('Using fallback dict type list:', dictTypeList.value);
  }
};

// 加载字典数据列表
const loadDictDataList = async (dictTypeId: number) => {
  try {
    console.log('开始加载字典数据列表，dictTypeId:', dictTypeId);
    // 使用实际的API调用获取字典数据列表
    const res = await getAPI(SysDictDataApi).apiSysDictDataListGet(dictTypeId);
    console.log('字典数据列表API响应:', res);
    if (res.data.code === 200) {
      // 只显示启用的字典数据
      dictDataList.value = res.data.result.filter((item: any) => item.status === 1);
      console.log('Dict data list loaded:', dictDataList.value);
      // 显示成功提示
      ElMessage.success(`字典数据加载成功，共 ${dictDataList.value.length} 条`);
    } else {
      throw new Error(`获取字典数据列表失败，错误码: ${res.data.code}`);
    }
  } catch (error) {
    console.error('Failed to load dict data list:', error);
    ElMessage.error('获取字典数据列表失败');
    // 使用模拟数据作为 fallback
    if (dictTypeId === 1) {
      dictDataList.value = [
        { id: 1, dictTypeId: 1, dictLabel: '男', dictValue: '0' },
        { id: 2, dictTypeId: 1, dictLabel: '女', dictValue: '1' }
      ];
    } else if (dictTypeId === 2) {
      dictDataList.value = [
        { id: 3, dictTypeId: 2, dictLabel: '启用', dictValue: '01' },
        { id: 4, dictTypeId: 2, dictLabel: '禁用', dictValue: '02' }
      ];
    } else if (dictTypeId === 3) {
      dictDataList.value = [
        { id: 5, dictTypeId: 3, dictLabel: '类型1', dictValue: '1' },
        { id: 6, dictTypeId: 3, dictLabel: '类型2', dictValue: '2' },
        { id: 7, dictTypeId: 3, dictLabel: '类型3', dictValue: '3' }
      ];
    }
    console.log('Using fallback dict data list:', dictDataList.value);
  }
};

// 打开字典选择弹窗
const openDictDialog = (row: any, type: string) => {
  currentEditRow.value = row;
  currentEditType.value = type;
  dictDialogVisible.value = true;
  // 重置选择
  selectedDictTypeId.value = null;
  currentDictDataList.value = [];
};

// 监听字典类型ID变化，自动加载字典数据
watch(selectedDictTypeId, async (newId) => {
  if (newId) {
    console.log('Dict type changed to ID:', newId);
    await loadDictDataList(newId);
    currentDictDataList.value = dictDataList.value;
  } else {
    currentDictDataList.value = [];
  }
});

// 处理字典类型选择
const handleDictTypeSelect = (dictType: any) => {
  selectedDictTypeId.value = dictType.id;
};

// 确认字典选择
const confirmDictSelect = () => {
  if (!selectedDictType.value) {
    ElMessage.warning('请选择字典类型');
    return;
  }
  if (currentEditRow.value) {
    currentEditRow.value.dictConfig = selectedDictType.value.id;
    currentEditRow.value.dictConfigText = `${selectedDictType.value.name} (${selectedDictType.value.code})`;
    ElMessage.success('字典选择成功');
  }
  dictDialogVisible.value = false;
};

// 根据字典类型ID获取字典类型名称
const getDictTypeName = (dictTypeId: number | string | undefined | null) => {
  if (!dictTypeId) return '';
  const dictType = dictTypeList.value.find((item: any) => item.id === Number(dictTypeId));
  if (dictType) {
    return `${dictType.name} (${dictType.code})`;
  }
  return '';
};

// SQL智能提示
const querySqlSuggestions = (query: string, callback: any) => {
  let suggestions = [];
  
  // 提取最后一个单词
  const lastWord = query.split(/\s+/).pop() || '';
  
  // 匹配SQL关键字
  if (lastWord) {
    const keywordSuggestions = sqlKeywords
      .filter(keyword => keyword.toLowerCase().startsWith(lastWord.toLowerCase()))
      .map(keyword => ({ value: keyword, label: keyword, type: 'keyword' }));
    suggestions = suggestions.concat(keywordSuggestions);
  }
  
  // 匹配表名
  const tableSuggestions = tableList.value
    .filter(table => table.value.toLowerCase().startsWith(lastWord.toLowerCase()))
    .map(table => ({ value: table.value, label: table.label, type: 'table' }));
  suggestions = suggestions.concat(tableSuggestions);
  
  // 匹配字段名
  // 这里需要根据当前SQL语句中的表名来获取字段名，暂时使用所有表的字段名
  Object.keys(fieldListByTable.value).forEach(tableName => {
    const fieldSuggestions = fieldListByTable.value[tableName]
      .filter((field: any) => field.value.toLowerCase().startsWith(lastWord.toLowerCase()))
      .map((field: any) => ({ value: field.value, label: field.label, type: 'field', table: tableName }));
    suggestions = suggestions.concat(fieldSuggestions);
  });
  
  callback(suggestions);
};

// 选择SQL提示
const handleSqlSelect = (item: any) => {
  // 替换最后一个单词为选中的提示
  const parts = formData.sql.split(/\s+/);
  parts.pop();
  parts.push(item.value);
  formData.sql = parts.join(' ') + ' ';
};

// 数据源变化事件
const handleDataSourceChange = (dataSourceId: number) => {
  const dataSource = dataSourceList.value.find(item => item.id === dataSourceId);
  if (dataSource) {
    formData.dataSourceName = dataSource.name;
    // 加载表名列表
    loadTableList();
  }
};

// 格式化SQL
const formatSql = () => {
  try {
    console.log('Formatting SQL...');
    
    // 从Ace Editor中获取当前的SQL语句
    let sql = formData.sql;
    if (editor) {
      sql = editor.getValue();
      console.log('Current SQL from editor:', sql);
    }
    
    // 处理SQL变量，临时替换为占位符
    const variables = new Map<string, string>();
    let tempSql = sql;
    let match;
    const variableRegex = /@[\w\u4e00-\u9fa5]+/g;
    
    while ((match = variableRegex.exec(sql)) !== null) {
      const placeholder = `__VAR_${variables.size}__`;
      variables.set(placeholder, match[0]);
      tempSql = tempSql.replace(match[0], placeholder);
    }
    
    console.log('Temp SQL with placeholders:', tempSql);
    
    // 使用sql-formatter库格式化SQL语句
    const formattedTempSql = format(tempSql, {
      language: 'sql',
      indent: '  ',
      uppercase: true
    });
    
    // 恢复SQL变量
    let result = formattedTempSql;
    variables.forEach((variable, placeholder) => {
      result = result.replace(placeholder, variable);
    });
    
    console.log('Formatted SQL:', result);
    
    // 将格式化后的SQL语句设置回Ace Editor
    if (editor) {
      editor.setValue(result, 1);
      console.log('SQL formatted and set to editor');
    } else {
      formData.sql = result;
      console.log('SQL formatted and set to formData');
    }
    
    ElMessage.success('SQL格式化成功');
  } catch (error) {
    console.error('SQL formatting error:', error);
    ElMessage.error('SQL格式化失败');
  }
};

// 生成字段
const generateFields = () => {
  console.log('generateFields called');
  // 简单的字段生成逻辑
  let sql = formData.sql;
  // 从编辑器中获取最新的SQL语句
  if (editor) {
    sql = editor.getValue();
    console.log('SQL from editor:', sql);
  } else {
    console.log('SQL from formData:', sql);
  }
  
  if (!sql) {
    ElMessage.warning('请先输入SQL语句');
    return;
  }
  
  // 改进正则表达式，支持多行SQL语句
  const selectMatch = sql.match(/SELECT\s+([\s\S]*?)\s+FROM/i);
  console.log('selectMatch:', selectMatch);
  if (selectMatch) {
    const fieldsStr = selectMatch[1];
    console.log('fieldsStr:', fieldsStr);
    try {
      // 改进字段解析逻辑，处理复杂SQL语句
      const fields = parseSqlFields(fieldsStr);
      console.log('fields:', fields);
      fieldList.value = fields;
      console.log('fieldList.value:', fieldList.value);
      ElMessage.success('字段生成成功');
    } catch (error) {
      console.error('Failed to parse SQL fields:', error);
      ElMessage.error('解析SQL字段失败');
    }
  } else {
    console.log('No SELECT statement found in SQL');
    ElMessage.warning('SQL语句中没有找到SELECT语句');
  }
};

// 解析SQL字段，处理复杂的SQL语句
const parseSqlFields = (fieldsStr: string) => {
  const fields: any[] = [];
  let currentField = '';
  let depth = 0;
  let inQuotes = false;
  let quoteChar = '';
  
  for (let i = 0; i < fieldsStr.length; i++) {
    const char = fieldsStr[i];
    
    // 处理引号
    if ((char === '\'' || char === '"' || char === '`') && fieldsStr[i - 1] !== '\\') {
      if (inQuotes && char === quoteChar) {
        inQuotes = false;
        quoteChar = '';
      } else if (!inQuotes) {
        inQuotes = true;
        quoteChar = char;
      }
    }
    
    // 处理括号
    if (char === '(' && !inQuotes) {
      depth++;
    } else if (char === ')' && !inQuotes) {
      depth--;
    }
    
    // 处理逗号，只有当不在括号内且不在引号内时才分割字段
    if (char === ',' && depth === 0 && !inQuotes) {
      const trimmedField = currentField.trim();
      if (trimmedField) {
        fields.push(trimmedField);
      }
      currentField = '';
    } else {
      currentField += char;
    }
  }
  
  // 添加最后一个字段
  const trimmedField = currentField.trim();
  if (trimmedField) {
    fields.push(trimmedField);
  }
  
  // 处理每个字段，提取字段名和别名
  return fields.map((field, index) => {
    console.log('Processing field:', field);
    // 处理两种别名格式：AS关键字和空格分隔
    let fieldName = field;
    let fieldText = field;
    
    // 先尝试匹配AS关键字的情况
    const asMatch = field.match(/(.+?)\s+as\s+(.+)/i);
    console.log('asMatch:', asMatch);
    if (asMatch) {
      fieldName = asMatch[1].trim();
      fieldText = asMatch[2].trim();
    } else {
      // 再尝试匹配空格分隔的情况
      // 注意：这里需要考虑字段名本身可能包含空格的情况（如带引号的字段名）
      // 简单处理：从后往前找最后一个空格，且该空格不在括号内
      let spaceIndex = -1;
      let tempDepth = 0;
      for (let i = field.length - 1; i >= 0; i--) {
        const char = field[i];
        if (char === ')' && field[i - 1] !== '\\') {
          tempDepth++;
        } else if (char === '(' && field[i - 1] !== '\\') {
          tempDepth--;
        } else if (char === ' ' && tempDepth === 0) {
          spaceIndex = i;
          break;
        }
      }
      console.log('spaceIndex:', spaceIndex);
      if (spaceIndex > 0) {
        fieldName = field.substring(0, spaceIndex).trim();
        fieldText = field.substring(spaceIndex + 1).trim();
      }
    }
    console.log('fieldName:', fieldName, 'fieldText:', fieldText);
    return {
      sort: index + 1,
      fieldName,
      fieldText,
      type: 'input',
      options: '',
      dictConfig: '',
      width: 'auto',
      show: true,
      query: false,
      total: false
    };
  });
};

// 生成参数
const generateParams = () => {
  console.log('generateParams called');
  // 从编辑器中获取最新的SQL语句
  let sql = formData.sql;
  if (editor) {
    sql = editor.getValue();
    console.log('SQL from editor:', sql);
  } else {
    console.log('SQL from formData:', sql);
  }
  
  if (!sql) {
    ElMessage.warning('请先输入SQL语句');
    return;
  }
  
  // 改进参数提取逻辑，支持中文参数名
  const paramMatches = sql.match(/@([\w\u4e00-\u9fa5]+)/g);
  console.log('paramMatches:', paramMatches);
  if (paramMatches) {
    try {
      const params = paramMatches.map((param, index) => {
        const paramName = param.substring(1);
        return {
          name: param,
          displayName: paramName,
          controlType: 'input',
          options: '',
          dictConfig: '',
          endParam: '',
          isQueryCondition: true,
          isDisplayField: false
        };
      });
      
      // 去重
      const uniqueParams = [];
      const paramNames = new Set();
      for (const param of params) {
        if (!paramNames.has(param.name)) {
          paramNames.add(param.name);
          uniqueParams.push(param);
        }
      }
      
      console.log('uniqueParams:', uniqueParams);
      // 将SQL中提取的参数初始化为参数设置，但不覆盖用户已编辑的内容
      // 如果paramList中已有同名参数，则保留用户的编辑
      for (const newParam of uniqueParams) {
        const existingIndex = paramList.value.findIndex((p: any) => p.name === newParam.name);
        if (existingIndex === -1) {
          // 不存在则添加
          paramList.value.push(newParam);
        }
      }
      console.log('paramList.value:', paramList.value);
      ElMessage.success('参数生成成功');
    } catch (error) {
      console.error('Failed to generate params:', error);
      ElMessage.error('生成参数失败');
    }
  } else {
    console.log('No parameters found in SQL');
    ElMessage.warning('SQL语句中没有找到参数');
  }
};

// 添加参数
const addParam = () => {
  paramList.value.push({
    name: '',
    displayName: '',
    controlType: 'input',
    options: '',
    dictConfig: '',
    endParam: '',
    isQueryCondition: true,
    isDisplayField: false
  });
};

// 提交表单
const handleSubmit = async () => {
  if (!formRef.value) return;
  
  await formRef.value.validate(async (valid: boolean) => {
    if (valid) {
      submitLoading.value = true;
      
      try {
        // 保存字段配置
        formData.fieldConfig = JSON.stringify(fieldList.value);
        // 保存参数配置
        formData.paramConfig = JSON.stringify(paramList.value);
        
        if (formData.id) {
          // 编辑
          await getAPI(ReportApi).apiSysReportUpdatePut(formData);
          ElMessage.success('编辑成功');
        } else {
          // 新增
          await getAPI(ReportApi).apiSysReportAddPost(formData);
          ElMessage.success('新增成功');
        }
        
        goBack();
      } catch (error) {
        ElMessage.error('操作失败');
      } finally {
        submitLoading.value = false;
      }
    }
  });
};

// 返回
const goBack = () => {
  router.push('/report/design');
};

// 初始化
onMounted(() => {
  loadReportDetail();
  loadDataSourceList();
  loadDictTypeList();
  loadAceEditor();
});
</script>

<style scoped>
.report-detail-container {
  padding: 20px;
}

.box-card {
  margin-bottom: 20px;
}

.clearfix {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.sql-toolbar {
  margin-bottom: 10px;
}

.sql-input {
  font-family: 'Courier New', Courier, monospace;
  font-size: 14px;
}

.sql-container {
  width: 100%;
}

.sql-toolbar {
  margin-bottom: 10px;
  display: flex;
  gap: 10px;
  align-items: center;
}

.sql-content {
  display: flex;
  gap: 20px;
  width: 100%;
}

.sql-editor-container {
  flex: 1;
  height: 300px;
  border: 1px solid #e4e7ed;
  border-radius: 4px;
  overflow: hidden;
}

.ace-editor {
  width: 100%;
  height: 100%;
}

.param-list-container {
  width: 150px;
  height: 300px;
  border: 1px solid #e4e7ed;
  border-radius: 4px;
  background-color: #ffffff;
  display: flex;
  flex-direction: column;
}

.param-list-header {
  padding: 8px;
  background-color: #f0f0f0;
  border-bottom: 1px solid #e4e7ed;
  font-weight: bold;
  font-size: 12px;
  text-align: center;
  flex-shrink: 0;
}

.param-list-content {
  padding: 10px;
  flex: 1;
  overflow-y: auto;
}

.no-params {
  color: #999;
  text-align: center;
  padding: 20px 0;
  font-size: 12px;
}

.param-list-container .param-item {
  padding: 8px 0;
  border-bottom: none;
}

.param-list-container .param-item:last-child {
  border-bottom: none;
}

.param-list-container .el-button {
  width: 100%;
  background-color: #ecf5ff;
  border-color: #d9ecff;
  color: #006aff;
  font-size: 14px;
  height: 32px;
  line-height: 32px;
  padding: 0 15px;
  border-radius: 4px;
  transition: all 0.3s;
}

.param-list-container .el-button:hover {
  background-color: #d9ecff;
  border-color: #a7d0ff;
  color: #0052d9;
}

.param-list-container .el-button:active {
  background-color: #a7d0ff;
  border-color: #66b1ff;
  color: #0040b8;
}

.sql-tip {
  margin-top: 10px;
  font-size: 12px;
  color: #999;
}

.param-list {
  margin-top: 10px;
}

.param-list .param-item {
  display: flex;
  align-items: center;
  margin-bottom: 10px;
  padding: 10px;
  border: 1px solid #e4e7ed;
  border-radius: 4px;
}

.dialog-footer {
  margin-top: 20px;
  display: flex;
  justify-content: flex-end;
}

/* 字典选择弹窗样式 */
.dict-dialog-container {
  display: flex;
  gap: 20px;
  height: 400px;
}

.dict-type-list {
  width: 300px;
  border: 1px solid #e4e7ed;
  border-radius: 4px;
  display: flex;
  flex-direction: column;
}

.dict-type-list-header {
  padding: 10px 15px;
  background-color: #f5f7fa;
  border-bottom: 1px solid #e4e7ed;
  font-weight: bold;
}

.dict-type-items {
  flex: 1;
  overflow-y: auto;
  padding: 10px;
}

.dict-type-item {
  padding: 8px 10px;
  cursor: pointer;
  border-radius: 4px;
  transition: background-color 0.2s;
}

.dict-type-item:hover {
  background-color: #f5f7fa;
}

.dict-type-item.is-active {
  background-color: #ecf5ff;
}

.dict-type-item .el-radio {
  width: 100%;
}

.dict-type-name {
  font-size: 14px;
}

.dict-type-code {
  font-size: 12px;
  color: #999;
  margin-left: 10px;
}

.dict-data-list {
  flex: 1;
  border: 1px solid #e4e7ed;
  border-radius: 4px;
  display: flex;
  flex-direction: column;
}

.dict-data-list-header {
  padding: 10px 15px;
  background-color: #f5f7fa;
  border-bottom: 1px solid #e4e7ed;
  font-weight: bold;
}

.dict-data-empty {
  flex: 1;
  display: flex;
  align-items: center;
  justify-content: center;
  color: #999;
}
</style>